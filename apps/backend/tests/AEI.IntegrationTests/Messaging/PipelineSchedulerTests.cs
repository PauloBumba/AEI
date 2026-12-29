using AEI.Application.Messaging;
using AEI.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AEI.IntegrationTests.Messaging;

/// <summary>
/// PipelineScheduler — lógica de "devido" das task queues batch.
/// Sem broker: IPipelineTasks é um fake que regista as chamadas;
/// o ServiceProvider real fornece o IServiceScopeFactory.
/// </summary>
public sealed class PipelineSchedulerTests
{
    private sealed class RecordingPipelineTasks : IPipelineTasks
    {
        public List<(DateTime Start, DateTime End)> Aggregations { get; } = [];
        public List<int> Predictions { get; } = [];

        public Task EnqueuePublicationValidationAsync(
            int publicationId, string? correlationId = null,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task EnqueueTerritoryResolutionAsync(
            int publicationId, string? correlationId = null,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task EnqueueAttentionAggregationAsync(
            DateTime windowStart, DateTime windowEnd,
            string? correlationId = null, CancellationToken cancellationToken = default)
        {
            Aggregations.Add((windowStart, windowEnd));
            return Task.CompletedTask;
        }

        public Task EnqueueNlpAnalysisAsync(
            int publicationId, string analysisType,
            string? correlationId = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task EnqueueEmbedIndexAsync(
            string ownerType, int ownerId,
            string? correlationId = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task EnqueuePredictionRunAsync(
            int electionYear, string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            Predictions.Add(electionYear);
            return Task.CompletedTask;
        }
    }

    private static (PipelineScheduler Scheduler, RecordingPipelineTasks Tasks, ServiceProvider Provider)
        CreateScheduler(Dictionary<string, string?>? config = null)
    {
        var tasks = new RecordingPipelineTasks();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(config ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IPipelineTasks>(tasks);
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        var provider = services.BuildServiceProvider();

        var scheduler = new PipelineScheduler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            configuration,
            provider.GetRequiredService<ILogger<PipelineScheduler>>());
        return (scheduler, tasks, provider);
    }

    [Fact]
    public async Task First_Run_Enqueues_Aggregate_And_Predict()
    {
        var (scheduler, tasks, provider) = CreateScheduler();
        await using var _ = provider;

        var now = new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        await scheduler.RunScheduledTasksAsync(now);

        var agg = Assert.Single(tasks.Aggregations);
        Assert.Equal(now.AddHours(-24), agg.Start);
        Assert.Equal(now, agg.End);
        Assert.Equal(new[] { 2027 }, tasks.Predictions);
    }

    [Fact]
    public async Task Second_Run_Within_Interval_Enqueues_Nothing()
    {
        var (scheduler, tasks, provider) = CreateScheduler();
        await using var _ = provider;

        var now = new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        await scheduler.RunScheduledTasksAsync(now);
        await scheduler.RunScheduledTasksAsync(now.AddHours(1));

        Assert.Single(tasks.Aggregations);
        Assert.Single(tasks.Predictions);
    }

    [Fact]
    public async Task Run_After_Interval_Enqueues_Again()
    {
        var (scheduler, tasks, provider) = CreateScheduler(new()
        {
            ["Pipeline:AggregateIntervalHours"] = "6",
            ["Pipeline:PredictIntervalHours"] = "12",
            ["Pipeline:ElectionYear"] = "2030",
        });
        await using var _ = provider;

        var now = new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        await scheduler.RunScheduledTasksAsync(now);

        // +7h: aggregate devido (6h), predict não (12h).
        await scheduler.RunScheduledTasksAsync(now.AddHours(7));
        Assert.Equal(2, tasks.Aggregations.Count);
        Assert.Single(tasks.Predictions);

        // +12h30: predict devido (12h); aggregate não — só 5h30 desde a
        // última agregação (+7h) e o intervalo é 6h.
        await scheduler.RunScheduledTasksAsync(now.AddHours(12).AddMinutes(30));
        Assert.Equal(2, tasks.Aggregations.Count);
        Assert.Equal(2, tasks.Predictions.Count);
        Assert.All(tasks.Predictions, y => Assert.Equal(2030, y));
    }
}
