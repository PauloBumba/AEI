using System.Text;
using AEI.Application.Common.Interfaces;
using AEI.Application.Knowledge.Ports;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Application.Predictions.Ports;
using AEI.Application.Signals.Ports;
using AEI.Domain.Electoral;
using AEI.Domain.Knowledge;
using AEI.Domain.Predictions;
using AEI.Domain.Signals;
using AEI.Domain.Territorial;
using AEI.Infrastructure.Messaging;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace AEI.IntegrationTests.Messaging;

/// <summary>
/// Task queues RabbitMQ fim-a-fim (EVENT_DRIVEN_ARCHITECTURE §3/§4):
/// Postgres + RabbitMQ em Testcontainers, MassTransit real.
///
/// - Task válida → consumer escreve ValidationRecord na fila editorial;
/// - Task envenenada → retries esgotados → DeadLetterFilter publica
///   DeadLetterEnvelope em `aei.dlq.aei.ingest.validate` e a fila
///   principal nunca trava.
/// </summary>
public sealed class TaskQueueIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RabbitMqContainer _rabbit =
        new RabbitMqBuilder("rabbitmq:3-alpine").Build();

    private ServiceProvider _services = null!;
    private IBusControl _bus = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await _rabbit.StartAsync();

        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Messaging:Enabled"] = "true",
                ["ConnectionStrings:RabbitMq"] = _rabbit.GetConnectionString(),
                // Testes não esperam ~21s de retries para chegar à DLQ.
                ["Messaging:TaskRetryIntervals"] = "50,100",
            }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(_postgres.GetConnectionString()));
        services.AddScoped<DbContext>(p => p.GetRequiredService<AeiDbContext>());
        services.AddScoped<IPublicationValidationStore, PublicationValidationStore>();
        services.AddScoped<ITerritoryResolutionStore, TerritoryResolutionStore>();
        services.AddScoped<IAnalyticsStore, AnalyticsStore>();
        services.AddScoped<INlpAnalysisStore, NlpAnalysisStore>();
        services.AddScoped<IEmbedIndexStore, EmbedIndexStore>();
        services.AddScoped<IPredictRunStore, PredictRunStore>();
        services.AddScoped<AEI.Infrastructure.Services.PredictionBacktester>();
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddSingleton<AEI.Application.Common.Interfaces.IAiGateway>(
            new StubAiGateway());
        services.AddAeiMessaging(config);

        _services = services.BuildServiceProvider();
        _bus = _services.GetRequiredService<IBusControl>();
        await _bus.StartAsync();

        // O hosted service não corre sem Generic Host — invoca-se
        // directamente para declarar as filas DLQ (caminho de prod).
        await new DeadLetterQueueBootstrap(config,
            _services.GetRequiredService<ILogger<DeadLetterQueueBootstrap>>())
            .StartAsync(default);

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.SocialPlatforms.Add(new SocialPlatform("facebook", "Facebook", "requires_credentials"));
        db.GeographicUnits.Add(new GeographicUnit("luanda", "Luanda", "province"));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _bus.StopAsync();
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbit.DisposeAsync();
    }

    private async Task<int> SeedPublicationAsync(
        string? provinceGuess = null, double? territoryConfidence = null)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var platform = await db.SocialPlatforms.AsNoTracking()
            .SingleAsync(p => p.Code == "facebook");
        var publication = new SocialPublication(
            platformId: platform.Id,
            externalContentId: $"mq-{Guid.NewGuid():N}",
            contentType: "post",
            collectedAt: DateTime.UtcNow,
            textContent: "Publicação de teste para a task queue",
            likes: 5,
            provinceGuess: provinceGuess,
            territoryConfidence: territoryConfidence);
        db.SocialPublications.Add(publication);
        await db.SaveChangesAsync();
        return publication.Id;
    }

    private async Task SendTaskAsync(PublicationValidateTask task)
    {
        var provider = _services.GetRequiredService<ISendEndpointProvider>();
        var endpoint = await provider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.IngestValidate}"));
        await endpoint.Send(task);
    }

    private async Task SendTerritoryTaskAsync(TerritoryResolveTask task)
    {
        var provider = _services.GetRequiredService<ISendEndpointProvider>();
        var endpoint = await provider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.TerritoryResolve}"));
        await endpoint.Send(task);
    }

    private async Task SendAnalyticsTaskAsync(AnalyticsAggregateTask task)
    {
        var provider = _services.GetRequiredService<ISendEndpointProvider>();
        var endpoint = await provider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.AnalyticsAggregate}"));
        await endpoint.Send(task);
    }

    private async Task SendNlpTaskAsync(NlpAnalyzeTask task)
    {
        var queue = task.AnalysisType switch
        {
            NlpAnalyzeTask.Entities => TaskQueues.NlpEntities,
            NlpAnalyzeTask.Sentiment => TaskQueues.NlpSentiment,
            NlpAnalyzeTask.Topics => TaskQueues.NlpTopics,
            _ => TaskQueues.NlpEntities,
        };
        var provider = _services.GetRequiredService<ISendEndpointProvider>();
        var endpoint = await provider.GetSendEndpoint(new Uri($"queue:{queue}"));
        await endpoint.Send(task);
    }

    private async Task<int> WaitForAnalysisAsync(int publicationId, string type)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.ContentAnalyses.AsNoTracking()
                .CountAsync(a => a.PublicationId == publicationId && a.AnalysisType == type);
            if (count > 0) return count;
            await Task.Delay(250);
        }
        return 0;
    }

    private async Task<int> WaitForEntityLinkCountAsync(int publicationId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.PublicationEntityLinks.AsNoTracking()
                .CountAsync(l => l.PublicationId == publicationId);
            if (count >= 2) return count;
            await Task.Delay(250);
        }
        return 0;
    }

    /// <summary>IAiGateway determinístico — responde JSON con base no conteúdo do prompt.</summary>
    private sealed class StubAiGateway : AEI.Application.Common.Interfaces.IAiGateway
    {
        public Task<(string? Text, string Provider)> CompleteAsync(
            string prompt, CancellationToken cancellationToken = default)
        {
            var text = prompt.Contains("sentimento")
                ? "{\"score\":0.4,\"label\":\"positive\",\"confidence\":0.8}"
                : prompt.Contains("entidades")
                    ? "[{\"entity_type\":\"party\",\"entity_reference\":\"party-abc\",\"confidence\":0.9}," +
                      "{\"entity_type\":\"person\",\"entity_reference\":\"Ana Silva\",\"confidence\":0.7}]"
                    : "[{\"topic\":\"economia\",\"confidence\":0.7}]";
            return Task.FromResult<(string?, string)>((text, "stub-llm"));
        }

        public Task<AEI.Application.Common.Interfaces.EmbedResult> EmbedAsync(
            string text, CancellationToken cancellationToken = default)
            => Task.FromResult(new AEI.Application.Common.Interfaces.EmbedResult(
                [0.1f, 0.2f, 0.3f], "stub-embed"));
    }

    private async Task SendEmbedTaskAsync(EmbedIndexTask task)
    {
        var provider = _services.GetRequiredService<ISendEndpointProvider>();
        var endpoint = await provider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.EmbedIndex}"));
        await endpoint.Send(task);
    }

    private async Task<int> WaitForEmbeddingCountAsync(string ownerType, int ownerId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.TextEmbeddings.AsNoTracking()
                .CountAsync(e => e.OwnerType == ownerType && e.OwnerId == ownerId);
            if (count > 0) return count;
            await Task.Delay(250);
        }
        return 0;
    }

    private async Task SendPredictTaskAsync(PredictRunTask task)
    {
        var provider = _services.GetRequiredService<ISendEndpointProvider>();
        var endpoint = await provider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.PredictRun}"));
        await endpoint.Send(task);
    }

    /// <summary>
    /// Semeia o cenário mínimo do modelo aei-attention-v0: eleição 2027,
    /// candidaturas, 2 províncias com população (Luanda c/ sinal,
    /// Benguela só prior 2022), 2 publicações c/ links candidate +
    /// sentimento, resultados oficiais 2022 e uma sondagem recente.
    /// </summary>
    private async Task SeedPredictionInputsAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();

        // Idempotente — a BD é partilhada por toda a classe de testes.
        if (await db.Elections.AnyAsync(e => e.Year == 2027)) return;

        var luanda = new Province("luanda", "Luanda", population: 8_000_000);
        var benguela = new Province("benguela", "Benguela", population: 2_000_000);
        db.Provinces.AddRange(luanda, benguela);

        var e2027 = new Election(2027, "presidential");
        var e2022 = new Election(2022, "presidential");
        db.Elections.AddRange(e2027, e2022);
        await db.SaveChangesAsync();

        var candA = new Candidacy("João Santos", electionId: e2027.Id);
        var candB = new Candidacy("Maria Ferreira", electionId: e2027.Id);
        db.Candidacies.AddRange(candA, candB);
        await db.SaveChangesAsync();

        // Prior oficial 2022 por província (mesmas candidaturas —
        // o prior liga por CandidacyId, não por nome). Votes permitem
        // a quota nacional oficial do backtest: A=900k, B=1.1M de 2M
        // → 45%/55%.
        db.ElectoralResults.AddRange(
            new ElectoralResult(e2022.Id, candA.Id, luanda.Id,
                votes: 600_000, percentage: 60m),
            new ElectoralResult(e2022.Id, candB.Id, luanda.Id,
                votes: 400_000, percentage: 40m),
            new ElectoralResult(e2022.Id, candA.Id, benguela.Id,
                votes: 300_000, percentage: 30m),
            new ElectoralResult(e2022.Id, candB.Id, benguela.Id,
                votes: 700_000, percentage: 70m));

        // Sinal social: Luanda, janela de 7 dias.
        var platform = await db.SocialPlatforms.AsNoTracking()
            .SingleAsync(p => p.Code == "facebook");
        var pubA = new SocialPublication(
            platformId: platform.Id, externalContentId: $"pred-a-{Guid.NewGuid():N}",
            contentType: "post", collectedAt: DateTime.UtcNow,
            publishedAt: DateTime.UtcNow.AddDays(-1),
            textContent: "comício de João Santos em Luanda",
            likes: 10, shares: 5, views: 1000, comments: 2,
            provinceGuess: "Luanda");
        var pubB = new SocialPublication(
            platformId: platform.Id, externalContentId: $"pred-b-{Guid.NewGuid():N}",
            contentType: "post", collectedAt: DateTime.UtcNow,
            publishedAt: DateTime.UtcNow.AddDays(-2),
            textContent: "Maria Ferreira responde",
            likes: 20, shares: 10, provinceGuess: "Luanda");
        db.SocialPublications.AddRange(pubA, pubB);
        await db.SaveChangesAsync();

        db.PublicationEntityLinks.AddRange(
            new PublicationEntityLink(pubA.Id, "candidate", "João Santos", 0.9, "llm"),
            new PublicationEntityLink(pubB.Id, "candidate", "Maria Ferreira", 0.8, "llm"));
        db.ContentAnalyses.Add(new ContentAnalysis(
            pubA.Id, "sentiment", DateTime.UtcNow,
            resultJson: "{\"score\":0.5,\"label\":\"positive\"}",
            modelVersion: "stub-llm"));

        // Sondagem âncora: 1000 entrevistas, campo há 10 dias, 60/40.
        var survey = new PollingSurvey("Pollster Teste",
            DateTime.UtcNow.AddDays(-20), DateTime.UtcNow.AddDays(-10), 1000);
        db.PollingSurveys.Add(survey);
        await db.SaveChangesAsync();
        db.PollingResults.AddRange(
            new PollingResult(survey.Id, 60m, candA.Id),
            new PollingResult(survey.Id, 40m, candB.Id));

        await db.SaveChangesAsync();
    }

    private async Task<int> WaitForRunCountAsync(int expected)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.PredictionRuns.AsNoTracking().CountAsync();
            if (count >= expected) return count;
            await Task.Delay(300);
        }
        return 0;
    }

    private async Task<int> WaitForMetricCountAsync(
        DateTime start, DateTime end, int expected)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.AttentionMetrics.AsNoTracking()
                .CountAsync(m => m.WindowStart == start && m.WindowEnd == end);
            if (count >= expected) return count;
            await Task.Delay(250);
        }
        return 0;
    }

    private async Task<int> WaitForLinkAsync(int publicationId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.MentionTerritoryLinks.AsNoTracking()
                .CountAsync(l => l.PublicationId == publicationId);
            if (count > 0) return count;
            await Task.Delay(250);
        }
        return 0;
    }

    private async Task<int> WaitForValidationAsync(int publicationId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.Set<AEI.Domain.Knowledge.ValidationRecord>()
                .CountAsync(v => v.EntityType == "publication" && v.EntityId == publicationId);
            if (count > 0) return count;
            await Task.Delay(250);
        }
        return 0;
    }

    private Task<string?> WaitForDeadLetterAsync()
        => WaitForQueueMessageAsync(TaskQueues.DeadLetterQueue(TaskQueues.IngestValidate));

    private async Task<string?> WaitForQueueMessageAsync(string queue)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            string? body = null;
            try
            {
                body = await TryGetQueueMessageAsync(queue);
            }
            catch (RabbitMQ.Client.Exceptions.OperationInterruptedException)
            {
                // fila ainda não declarada — continua a esperar
            }
            if (body != null) return body;
            await Task.Delay(300);
        }
        return null;
    }

    private async Task<string?> TryGetQueueMessageAsync(string queue)
    {
        var factory = new ConnectionFactory { Uri = new Uri(_rabbit.GetConnectionString()) };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        var result = await channel.BasicGetAsync(queue, autoAck: true);
        if (result == null) return null;
        return Encoding.UTF8.GetString(result.Body.Span);
    }

    [Fact]
    public async Task Valid_Task_Writes_ValidationRecord()
    {
        var publicationId = await SeedPublicationAsync();
        await SendTaskAsync(new PublicationValidateTask
        {
            PublicationId = publicationId,
            CorrelationId = "test-correlation",
        });

        Assert.Equal(1, await WaitForValidationAsync(publicationId));

        // Replay da mesma task (outro TaskId) não duplica — dedup por publicação.
        await SendTaskAsync(new PublicationValidateTask { PublicationId = publicationId });
        await Task.Delay(2000);
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        Assert.Equal(1, await db.Set<AEI.Domain.Knowledge.ValidationRecord>()
            .CountAsync(v => v.EntityType == "publication" && v.EntityId == publicationId));
    }

    [Fact]
    public async Task Poisoned_Task_Goes_To_Dlq_After_Retries()
    {
        // PublicationId <= 0 → ArgumentException no consumer → retries
        // esgotados → DeadLetterFilter → aei.dlq.aei.ingest.validate.
        await SendTaskAsync(new PublicationValidateTask { PublicationId = -1 });

        var body = await WaitForDeadLetterAsync();

        if (body == null)
        {
            var errorBody = await WaitForQueueMessageAsync(
                $"{TaskQueues.IngestValidate}_error");
            Assert.True(false,
                $"DLQ vazia; _error={(errorBody == null ? "vazia" : errorBody[..Math.Min(400, errorBody.Length)])}");
        }
        Assert.Contains("PublicationValidateTask", body);
        Assert.Contains("ingest.validate", body);
    }

    [Fact]
    public async Task Territory_Task_Creates_Link_When_Guess_Matches_Province()
    {
        var publicationId = await SeedPublicationAsync(
            provinceGuess: "Luanda", territoryConfidence: 0.8);
        await SendTerritoryTaskAsync(new TerritoryResolveTask { PublicationId = publicationId });

        Assert.Equal(1, await WaitForLinkAsync(publicationId));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var link = await db.MentionTerritoryLinks.AsNoTracking()
            .SingleAsync(l => l.PublicationId == publicationId);
        Assert.Equal("luanda", link.ProvinceCode);
        Assert.Equal(0.8, link.Confidence);
        Assert.Contains("province_guess", link.Evidence);
    }

    [Fact]
    public async Task Territory_Task_Skips_Without_Guess_Or_Unknown()
    {
        var noGuess = await SeedPublicationAsync();
        var unknown = await SeedPublicationAsync(provinceGuess: "Narnia");

        await SendTerritoryTaskAsync(new TerritoryResolveTask { PublicationId = noGuess });
        await SendTerritoryTaskAsync(new TerritoryResolveTask { PublicationId = unknown });

        // Espera generosa — se criasse links, apareciam já.
        await Task.Delay(3000);
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        Assert.Equal(0, await db.MentionTerritoryLinks.AsNoTracking()
            .CountAsync(l => l.PublicationId == noGuess || l.PublicationId == unknown));
    }

    [Fact]
    public async Task Analytics_Task_Recomputes_Window_Metrics()
    {
        var start = DateTime.UtcNow.AddHours(-1);
        var end = DateTime.UtcNow.AddHours(1);

        var pub1 = await SeedPublicationAsync();
        var pub2 = await SeedPublicationAsync();

        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            db.MentionTerritoryLinks.Add(new MentionTerritoryLink(
                "luanda", "evidência de teste", publicationId: pub1));
            db.PublicationEntityLinks.AddRange(
                new PublicationEntityLink(pub1, "party", "party-abc", 0.9, "test"),
                new PublicationEntityLink(pub2, "party", "party-abc", 0.8, "test"));
            await db.SaveChangesAsync();
        }

        await SendAnalyticsTaskAsync(new AnalyticsAggregateTask
        {
            WindowStart = start, WindowEnd = end,
        });

        // national + province(luanda) + entity(party/party-abc) = 3
        Assert.Equal(3, await WaitForMetricCountAsync(start, end, 3));

        await using var verify = _services.CreateAsyncScope();
        var metrics = await verify.ServiceProvider.GetRequiredService<AeiDbContext>()
            .AttentionMetrics.AsNoTracking()
            .Where(m => m.WindowStart == start && m.WindowEnd == end)
            .ToListAsync();

        var national = metrics.Single(m => m.Scope == "national");
        Assert.Equal(2, national.PublicationsCount);
        Assert.Equal(10, national.TotalEngagement); // 2 × likes:5
        Assert.Null(national.SentimentScore);

        var province = metrics.Single(m => m.Scope == "province");
        Assert.Equal("luanda", province.ProvinceCode);
        Assert.Equal(1, province.PublicationsCount);

        var entity = metrics.Single(m => m.Scope == "entity");
        Assert.Equal("party", entity.EntityType);
        Assert.Equal("party-abc", entity.EntityReference);
        Assert.Equal(2, entity.PublicationsCount);
    }

    [Fact]
    public async Task Analytics_Task_Recompute_Is_Idempotent()
    {
        var start = DateTime.UtcNow.AddHours(-2);
        var end = DateTime.UtcNow.AddHours(2);
        await SeedPublicationAsync();

        // Duas tasks com janelas iguais (TaskIds diferentes) — a
        // segunda substitui a primeira, não duplica.
        await SendAnalyticsTaskAsync(new AnalyticsAggregateTask
        { WindowStart = start, WindowEnd = end });
        Assert.True(await WaitForMetricCountAsync(start, end, 1) >= 1);

        await SendAnalyticsTaskAsync(new AnalyticsAggregateTask
        { WindowStart = start, WindowEnd = end });
        await Task.Delay(2000);

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var national = await db.AttentionMetrics.AsNoTracking()
            .Where(m => m.WindowStart == start && m.WindowEnd == end
                && m.Scope == "national")
            .ToListAsync();
        Assert.Single(national);
    }

    [Fact]
    public async Task Analytics_Task_Invalid_Window_Goes_To_Dlq()
    {
        var end = DateTime.UtcNow;
        await SendAnalyticsTaskAsync(new AnalyticsAggregateTask
        {
            WindowStart = end, WindowEnd = end.AddHours(-1), // end < start
        });

        var body = await WaitForQueueMessageAsync(
            TaskQueues.DeadLetterQueue(TaskQueues.AnalyticsAggregate));

        Assert.NotNull(body);
        Assert.Contains("AnalyticsAggregateTask", body);
    }

    [Fact]
    public async Task Nlp_Entities_Task_Writes_Analysis_And_Entity_Links()
    {
        var publicationId = await SeedPublicationAsync();

        // Duas tasks com TaskIds diferentes — a segunda é dedup por HasAnalysisAsync.
        await SendNlpTaskAsync(new NlpAnalyzeTask
        { PublicationId = publicationId, AnalysisType = NlpAnalyzeTask.Entities });
        await SendNlpTaskAsync(new NlpAnalyzeTask
        { PublicationId = publicationId, AnalysisType = NlpAnalyzeTask.Entities });

        Assert.Equal(1, await WaitForAnalysisAsync(publicationId, "entities"));
        Assert.Equal(2, await WaitForEntityLinkCountAsync(publicationId));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var analysis = await db.ContentAnalyses.AsNoTracking()
            .SingleAsync(a => a.PublicationId == publicationId && a.AnalysisType == "entities");
        Assert.Equal("stub-llm", analysis.ModelVersion);

        var links = await db.PublicationEntityLinks.AsNoTracking()
            .Where(l => l.PublicationId == publicationId).ToListAsync();
        Assert.Contains(links, l => l.EntityType == "party" && l.EntityReference == "party-abc"
            && l.Method == "llm" && l.Confidence == 0.9);
        Assert.Contains(links, l => l.EntityType == "person" && l.EntityReference == "Ana Silva");
    }

    [Fact]
    public async Task Nlp_Sentiment_And_Topics_Write_Analyses()
    {
        var publicationId = await SeedPublicationAsync();

        await SendNlpTaskAsync(new NlpAnalyzeTask
        { PublicationId = publicationId, AnalysisType = NlpAnalyzeTask.Sentiment });
        await SendNlpTaskAsync(new NlpAnalyzeTask
        { PublicationId = publicationId, AnalysisType = NlpAnalyzeTask.Topics });

        Assert.Equal(1, await WaitForAnalysisAsync(publicationId, "sentiment"));
        Assert.Equal(1, await WaitForAnalysisAsync(publicationId, "topics"));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var sentiment = await db.ContentAnalyses.AsNoTracking()
            .SingleAsync(a => a.PublicationId == publicationId && a.AnalysisType == "sentiment");
        Assert.Contains("positive", sentiment.ResultJson);
        Assert.Equal(0.8, sentiment.Confidence);
    }

    [Fact]
    public async Task Nlp_Invalid_AnalysisType_Goes_To_Dlq()
    {
        var publicationId = await SeedPublicationAsync();
        await SendNlpTaskAsync(new NlpAnalyzeTask
        { PublicationId = publicationId, AnalysisType = "bogus" });

        var body = await WaitForQueueMessageAsync(
            TaskQueues.DeadLetterQueue(TaskQueues.NlpEntities));

        Assert.NotNull(body);
        Assert.Contains("NlpAnalyzeTask", body);
    }

    [Fact]
    public async Task Embed_Publication_Task_Writes_TextEmbedding_Once()
    {
        var publicationId = await SeedPublicationAsync();

        // Duas tasks — a segunda é dedup por HasEmbeddingAsync.
        await SendEmbedTaskAsync(new EmbedIndexTask
        { OwnerType = EmbedIndexTask.Publication, OwnerId = publicationId });
        await SendEmbedTaskAsync(new EmbedIndexTask
        { OwnerType = EmbedIndexTask.Publication, OwnerId = publicationId });

        Assert.Equal(1, await WaitForEmbeddingCountAsync("publication", publicationId));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var embedding = await db.TextEmbeddings.AsNoTracking()
            .SingleAsync(e => e.OwnerType == "publication" && e.OwnerId == publicationId);
        Assert.Equal("stub-embed", embedding.Model);
        Assert.Contains("0.1", embedding.EmbeddingJson);
    }

    [Fact]
    public async Task Embed_Document_Task_Writes_TextEmbedding()
    {
        int documentId;
        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var doc = new Document("Lei Orgânica Teste", DateTime.UtcNow,
                "lei", "descrição do diploma");
            db.Documents.Add(doc);
            await db.SaveChangesAsync();
            documentId = doc.Id;
        }

        await SendEmbedTaskAsync(new EmbedIndexTask
        { OwnerType = EmbedIndexTask.Document, OwnerId = documentId });

        Assert.Equal(1, await WaitForEmbeddingCountAsync("document", documentId));
    }

    [Fact]
    public async Task Embed_Missing_Owner_Writes_Nothing()
    {
        await SendEmbedTaskAsync(new EmbedIndexTask
        { OwnerType = EmbedIndexTask.Publication, OwnerId = 999999 });

        // Owner inexistente → skip honesto: nada na DLQ, nada na BD.
        await Task.Delay(3000);
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        Assert.False(await db.TextEmbeddings.AnyAsync(
            e => e.OwnerType == "publication" && e.OwnerId == 999999));
    }

    [Fact]
    public async Task Embed_Invalid_OwnerType_Goes_To_Dlq()
    {
        await SendEmbedTaskAsync(new EmbedIndexTask
        { OwnerType = "bogus", OwnerId = 1 });

        var body = await WaitForQueueMessageAsync(
            TaskQueues.DeadLetterQueue(TaskQueues.EmbedIndex));

        Assert.NotNull(body);
        Assert.Contains("EmbedIndexTask", body);
    }

    [Fact]
    public async Task Predict_Run_Writes_Run_Estimates_And_Scenarios()
    {
        await SeedPredictionInputsAsync();
        await SendPredictTaskAsync(new PredictRunTask { ElectionYear = 2027 });

        Assert.True(await WaitForRunCountAsync(1) >= 1);

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var run = await db.PredictionRuns.AsNoTracking()
            .OrderByDescending(r => r.Id).FirstAsync();

        var model = await db.PredictionModels.AsNoTracking()
            .SingleAsync(m => m.Id == run.ModelId);
        Assert.Equal("aei-attention-v0", model.Name);
        Assert.Equal("0.4.0", model.Version);
        Assert.NotNull(run.ElectionId);
        Assert.Contains("window_days", run.InputSnapshot);
        Assert.Contains("poll_weight", run.InputSnapshot);
        Assert.Contains("entrevistas", run.InputSnapshot);

        var estimates = await db.PredictionEstimates.AsNoTracking()
            .Where(e => e.RunId == run.Id).ToListAsync();
        Assert.Equal(2, estimates.Count);

        var candA = await db.Candidacies.AsNoTracking()
            .SingleAsync(c => c.FullName == "João Santos");
        var estA = estimates.Single(e => e.CandidacyId == candA.Id);
        var estB = estimates.Single(e => e.CandidacyId != candA.Id);

        // Atenção+prior+sondagem favorecem João Santos; B também estimado.
        Assert.True(estA.PointEstimate > estB.PointEstimate);
        Assert.True(estA.PointEstimate is > 40m and < 80m);
        Assert.True(estA.LowerBound < estA.PointEstimate);
        Assert.True(estA.UpperBound > estA.PointEstimate);
        Assert.Contains("atenção≠voto", estA.UncertaintyNote);

        // pct estimado soma ~100 (ponto, não limites).
        Assert.InRange(
            estimates.Sum(e => e.PointEstimate ?? 0), 99m, 101m);

        var scenarios = await db.PredictionScenarios.AsNoTracking()
            .Where(s => s.RunId == run.Id).ToListAsync();
        Assert.Equal(3, scenarios.Count);
        Assert.Contains(scenarios, s => s.Name == "Vitória no 1º turno");
    }

    [Fact]
    public async Task Predict_Run_Is_Append_Only_Per_Task()
    {
        // Segunda task = nova run (PredictionRun é append-only — cada
        // execução é datada e versionada, nunca UPDATE).
        await SeedPredictionInputsAsync();
        int before;
        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            before = await db.PredictionRuns.AsNoTracking().CountAsync();
        }

        await SendPredictTaskAsync(new PredictRunTask { ElectionYear = 2027 });
        Assert.True(await WaitForRunCountAsync(before + 1) >= before + 1);
    }

    [Fact]
    public async Task Predict_Invalid_Year_Goes_To_Dlq()
    {
        await SendPredictTaskAsync(new PredictRunTask { ElectionYear = 1800 });

        var body = await WaitForQueueMessageAsync(
            TaskQueues.DeadLetterQueue(TaskQueues.PredictRun));

        Assert.NotNull(body);
        Assert.Contains("PredictRunTask", body);
    }

    /// <summary>
    /// Após cada run, o consumer corre backtest (backtest.py) +
    /// calibração poll_weight (calibrate.py). Semeia uma run 2022
    /// "histórica" com estimativas 50/50 — oficial é 45/55 →
    /// MAE=RMSE=5pp, acc_top2=1.
    /// </summary>
    [Fact]
    public async Task Predict_Run_Triggers_Backtest_And_Calibration()
    {
        await SeedPredictionInputsAsync();

        // Run histórica de 2022 com estimativa errada (50/50 vs 45/55).
        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var e2022 = await db.Elections.AsNoTracking()
                .SingleAsync(e => e.Year == 2022);
            var candA = await db.Candidacies.AsNoTracking()
                .SingleAsync(c => c.FullName == "João Santos");
            var candB = await db.Candidacies.AsNoTracking()
                .SingleAsync(c => c.FullName == "Maria Ferreira");
            var model = new PredictionModel(
                "test-backtest", "1.0.0", "seed histórico", isActive: true);
            db.PredictionModels.Add(model);
            await db.SaveChangesAsync();
            var run = new PredictionRun(
                model.Id, DateTime.UtcNow, e2022.Id, "{}");
            db.PredictionRuns.Add(run);
            await db.SaveChangesAsync();
            db.PredictionEstimates.AddRange(
                new PredictionEstimate(run.Id, 50m, candidacyId: candA.Id),
                new PredictionEstimate(run.Id, 50m, candidacyId: candB.Id));
            await db.SaveChangesAsync();
        }

        await SendPredictTaskAsync(new PredictRunTask { ElectionYear = 2027 });

        Assert.True(await WaitForBacktestMetricAsync("mae") >= 1);

        await using var verify = _services.CreateAsyncScope();
        var vdb = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var e2022Id = await vdb.Elections.AsNoTracking()
            .Where(e => e.Year == 2022).Select(e => e.Id).SingleAsync();

        var backtests = await vdb.BacktestResults.AsNoTracking()
            .Where(b => b.ElectionId == e2022Id).ToListAsync();
        Assert.Contains(backtests, b => b.Metric == "mae"
            && Math.Abs((b.Value ?? 0) - 5.0) < 0.01);
        Assert.Contains(backtests, b => b.Metric == "rmse"
            && Math.Abs((b.Value ?? 0) - 5.0) < 0.01);
        Assert.Contains(backtests, b => b.Metric == "acc_top2"
            && Math.Abs((b.Value ?? 0) - 1.0) < 0.01);

        // Calibração da run 2027: poll_weight_suggestion ∈ [0.4, 0.8]
        // + attention_poll_mae — alimenta o w_poll das próximas runs.
        Assert.True(await WaitForBacktestMetricAsync("poll_weight_suggestion") >= 1);
        var calib = await vdb.BacktestResults.AsNoTracking()
            .Where(b => b.Metric == "poll_weight_suggestion").ToListAsync();
        Assert.All(calib, b => Assert.InRange(b.Value ?? 0, 0.4, 0.8));
        Assert.True(await vdb.BacktestResults.AsNoTracking()
            .CountAsync(b => b.Metric == "attention_poll_mae") >= 1);
    }

    private async Task<int> WaitForBacktestMetricAsync(string metric)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var count = await db.BacktestResults.AsNoTracking()
                .CountAsync(b => b.Metric == metric);
            if (count > 0) return count;
            await Task.Delay(300);
        }
        return 0;
    }
}
