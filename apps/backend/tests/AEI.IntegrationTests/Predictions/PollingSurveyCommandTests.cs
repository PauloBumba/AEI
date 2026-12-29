using System.Security.Claims;
using AEI.Application.Predictions.Commands;
using AEI.Domain.Electoral;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Predictions;

/// <summary>
/// RegisterPollingSurveyCommand — registo de sondagens com resultados
/// (Admin|Operator, auditado). Sondagem + resultados na mesma UoW;
/// metodologia obrigatória (DOMAIN_MODEL.md §9).
/// </summary>
[Collection("AeiApi")]
public class PollingSurveyCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "polls@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private async Task<int> EnsureCandidacyAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var name = $"Candidato Poll {Guid.NewGuid():N}";
        var existing = await db.Candidacies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.FullName == name);
        if (existing != null) return existing.Id;
        var candidacy = new Candidacy(name);
        db.Candidacies.Add(candidacy);
        await db.SaveChangesAsync();
        return candidacy.Id;
    }

    [Fact]
    public async Task Operator_Registers_Survey_With_Results()
    {
        var candidacyId = await EnsureCandidacyAsync();

        int surveyId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var survey = await mediator.Send(new RegisterPollingSurveyCommand(
                "IPSOS", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
                SampleSize: 1500, Methodology: "CATI, amostra probabilística",
                SourceReference: "Relatório IPSOS 2026",
                Results:
                [
                    new PollingResultInput(candidacyId, 42.5m, 2.1m),
                    new PollingResultInput(null, 30.0m),
                ]));
            surveyId = survey.Id;
            Assert.True(surveyId > 0);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var stored = await db.PollingSurveys.AsNoTracking()
            .Include(s => s.Results)
            .SingleAsync(s => s.Id == surveyId);
        Assert.Equal("IPSOS", stored.Pollster);
        Assert.Equal(1500, stored.SampleSize);
        Assert.Equal(2, stored.Results.Count);
        // Fixup EF: SurveyId real nos resultados (survey.Id era 0 no handler).
        Assert.All(stored.Results, r => Assert.Equal(surveyId, r.SurveyId));
        Assert.Equal(42.5m, stored.Results
            .Single(r => r.CandidacyId == candidacyId).Percentage);
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

            // Metodologia obrigatória (só sondagens documentadas entram).
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", start, end, 1000, Methodology: " ")));

            // Pollster vazio / datas invertidas / amostra inválida → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    " ", start, end, 1000, "CATI")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", end, start, 1000, "CATI")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", start, end, 0, "CATI")));

            // Percentage fora de [0,100] → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", start, end, 1000, "CATI",
                    Results: [new PollingResultInput(null, 101m)])));

            // Candidacy inexistente → 404.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", start, end, 1000, "CATI",
                    Results: [new PollingResultInput(999999, 50m)])));
        }
    }

    // Separado: IHttpContextAccessor é AsyncLocal.
    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", DateTime.UtcNow, DateTime.UtcNow, 100, "CATI")));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterPollingSurveyCommand(
                    "X", DateTime.UtcNow, DateTime.UtcNow, 100, "CATI")));
        }
    }

    [Fact]
    public async Task Writes_Are_Audited()
    {
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new RegisterPollingSurveyCommand(
                $"Pollster {Guid.NewGuid():N}",
                new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 2, 5, 0, 0, 0, DateTimeKind.Utc),
                800, "Face-to-face"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "RegisterPollingSurveyCommand"
                && a.EntityType == "PollingSurvey")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("polls@aei.test", audit.Actor);
    }
}
