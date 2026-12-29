using AEI.Application.Common;
using AEI.Application.Predictions.Ports;
using AEI.Application.Predictions.Queries;
using AEI.Domain.Electoral;
using AEI.Domain.Predictions;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Predictions;

/// <summary>
/// Bounded context Predictions — queries CQRS contra PostgreSQL real.
/// Semeia modelo, runs, estimativas com incerteza, cenários,
/// backtests e sondagens; valida ordenação, joins e vazio honesto.
/// </summary>
public sealed class PredictionsIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(_postgres.GetConnectionString()));
        services.AddScoped<DbContext>(p => p.GetRequiredService<AeiDbContext>());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AeiRoles).Assembly,
            typeof(AEI.Infrastructure.Services.DependencyInjection).Assembly));
        services.AddScoped<IPredictionRepository, PredictionRepository>();
        services.AddScoped<IPollingRepository, PollingRepository>();

        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private static async Task SeedAsync(AeiDbContext db)
    {
        var election = new Election(2027, "gerais");
        var party = new PoliticalParty("UNITA", "União Nacional para a Independência Total de Angola",
            new DateTime(1962, 3, 13, 0, 0, 0, DateTimeKind.Utc));
        db.Elections.Add(election);
        db.PoliticalParties.Add(party);
        await db.SaveChangesAsync();

        var cand = new Candidacy("Adalberto Costa Júnior", partyId: party.Id);
        db.Candidacies.Add(cand);
        await db.SaveChangesAsync();

        var model = new PredictionModel("attention-index", "v1", "índice de atenção calibrado", true);
        db.PredictionModels.Add(model);
        await db.SaveChangesAsync();

        var oldRun = new PredictionRun(model.Id, DateTime.UtcNow.AddDays(-10), election.Id);
        var newRun = new PredictionRun(model.Id, DateTime.UtcNow.AddDays(-1), election.Id);
        db.PredictionRuns.AddRange(oldRun, newRun);
        await db.SaveChangesAsync();

        db.PredictionEstimates.AddRange(
            new PredictionEstimate(newRun.Id, 42.5m, cand.Id, "national",
                lowerBound: 38m, upperBound: 47m, uncertaintyNote: "amostra de sinais limitada"),
            new PredictionEstimate(newRun.Id, 30m, null, "LUA",
                lowerBound: 25m, upperBound: 35m),
            new PredictionEstimate(oldRun.Id, 50m, cand.Id, "national"));
        db.PredictionScenarios.AddRange(
            new PredictionScenario(newRun.Id, "base", 0.6m, "tendência atual mantém-se"),
            new PredictionScenario(newRun.Id, "otimista", 0.25m, "mobilização superior ao esperado"));
        db.BacktestResults.AddRange(
            new BacktestResult(model.Id, "mae", 4.2, election.Id, "backtest 2022"));

        var pollster = new PollingSurvey("ISPU", DateTime.UtcNow.AddDays(-30),
            DateTime.UtcNow.AddDays(-20), 1200, "amostra nacional probabilística",
            "relatório ISPU 2026");
        db.PollingSurveys.Add(pollster);
        await db.SaveChangesAsync();
        db.PollingResults.AddRange(
            new PollingResult(pollster.Id, 45m, cand.Id, 2.5m),
            new PollingResult(pollster.Id, 30m, null, 2.5m));

        await db.SaveChangesAsync();
    }

    private IMediator Mediator => _services.GetRequiredService<IMediator>();

    [Fact]
    public async Task GetLatestPrediction_Returns_Run_With_Estimates_And_Scenarios()
    {
        var result = await Mediator.Send(new GetLatestPredictionQuery());

        Assert.NotNull(result);
        Assert.Equal("attention-index", result!.ModelName);
        Assert.Equal("v1", result.ModelVersion);
        Assert.Equal(2027, result.ElectionYear);
        Assert.Contains("não são resultados oficiais", result.Disclaimer);

        // Estimativas da run mais recente (2), ordenadas por PointEstimate desc.
        Assert.Equal(2, result.Estimates.Count);
        Assert.Equal(42.5m, result.Estimates[0].PointEstimate);
        Assert.Equal(38m, result.Estimates[0].LowerBound);
        Assert.Equal(47m, result.Estimates[0].UpperBound);
        Assert.Equal("Adalberto Costa Júnior", result.Estimates[0].CandidacyName);
        Assert.Equal("UNITA", result.Estimates[0].PartyAcronym);
        Assert.Equal("LUA", result.Estimates[1].ProvinceCode);

        // Cenários por probabilidade desc.
        Assert.Equal(2, result.Scenarios.Count);
        Assert.Equal("base", result.Scenarios[0].Name);
        Assert.Equal(0.6m, result.Scenarios[0].Probability);
    }

    [Fact]
    public async Task GetPredictionRuns_Orders_By_RunAt_Desc_With_Counts()
    {
        var result = await Mediator.Send(new GetPredictionRunsQuery());

        Assert.Equal(2, result.Count);
        Assert.True(result[0].RunAt > result[1].RunAt);
        Assert.Equal("attention-index", result[0].ModelName);
        Assert.Equal(2, result[0].EstimatesCount); // run recente
        Assert.Equal(1, result[1].EstimatesCount); // run antiga
    }

    [Fact]
    public async Task GetPollingSurveys_Returns_Results_Ordered_By_Percentage()
    {
        var result = await Mediator.Send(new GetPollingSurveysQuery());

        var survey = Assert.Single(result);
        Assert.Equal("ISPU", survey.Pollster);
        Assert.Equal(1200, survey.SampleSize);
        Assert.Equal(2, survey.Results.Count);
        Assert.Equal(45m, survey.Results[0].Percentage);
        Assert.Equal("Adalberto Costa Júnior", survey.Results[0].CandidacyName);
        Assert.Equal(2.5m, survey.Results[0].MarginOfError);
    }

    [Fact]
    public async Task GetBacktestResults_Returns_Metrics_With_Model()
    {
        var result = await Mediator.Send(new GetBacktestResultsQuery());

        var backtest = Assert.Single(result);
        Assert.Equal("mae", backtest.Metric);
        Assert.Equal(4.2, backtest.Value);
        Assert.Equal(2027, backtest.ElectionYear);
        Assert.Equal("attention-index", backtest.ModelName);
    }
}
