using System.Text.Json;
using AEI.Api;
using AEI.Api.Domain;
using AEI.Api.Messaging;
using Hangfire;
using Hangfire.PostgreSql;
using MassTransit;
using MassTransit.KafkaIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Gemini API key via user-secrets/config (nunca commitada) → env var para o Research Desk
var geminiCfg = builder.Configuration["Gemini:ApiKey"];
if (!string.IsNullOrWhiteSpace(geminiCfg))
    Environment.SetEnvironmentVariable("AEI_GEMINI_API_KEY", geminiCfg);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS — frontend dev (Vite :5173) e produção configurável via Frontend:Origins
builder.Services.AddCors(opt => opt.AddPolicy("aei", p =>
    p.WithOrigins((builder.Configuration["Frontend:Origins"] ?? "http://localhost:5173")
                  .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
     .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<AeiDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<DemoTaskConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(new Uri(builder.Configuration.GetConnectionString("RabbitMq")!));
        cfg.ReceiveEndpoint("aei.demo.tasks", e =>
            e.ConfigureConsumer<DemoTaskConsumer>(ctx));
    });

    // Kafka transport (event streaming) — rider MassTransit
    x.AddRider(rider =>
    {
        rider.AddConsumer<DemoEventConsumer>();
        rider.AddProducer<DemoEventMessage>("aei.demo.events");
        rider.UsingKafka((ctx, kafka) =>
        {
            kafka.Host(builder.Configuration["Kafka:BootstrapServers"]);
            kafka.TopicEndpoint<DemoEventMessage>("aei.demo.events", "aei-demo-group", e =>
            {
                e.ConfigureConsumer<DemoEventConsumer>(ctx);
            });
        });
    });
});

builder.Services.AddHttpClient();
// Redis com fallback: se estiver indisponível, a app continua sem cache
// (ResilientDistributedCache engole as falhas de ligação).
builder.Services.AddSingleton(sp => new RedisCache(Options.Create(new RedisCacheOptions
{
    Configuration = builder.Configuration["Redis:Connection"] ?? "localhost:6379,abortConnect=false"
})));
builder.Services.AddSingleton<IDistributedCache>(sp =>
    new ResilientDistributedCache(sp.GetRequiredService<RedisCache>()));

// Hangfire — agendamento/orquestração de jobs (storage no próprio Postgres).
builder.Services.AddHangfire(cfg =>
    cfg.UsePostgreSqlStorage(builder.Configuration.GetConnectionString("Postgres")));
builder.Services.AddHangfireServer();
builder.Services.AddTransient<ResearchGapRetryJob>();

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!, name: "postgres");

var app = builder.Build();

// Aplica migrations (schema versionado) e seed inicial (dev).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.SeedAsync(db);
}

// Re-tenta lacunas do Research Desk diariamente (aprendizagem contínua).
// API service-based — a estática exige JobStorage.Current que não está definido.
using (var scope = app.Services.CreateScope())
{
    var recurring = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
    recurring.AddOrUpdate<ResearchGapRetryJob>("research-gap-retry", j => j.Run(), Cron.Daily(3));
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("aei");
app.UseHangfireDashboard("/hangfire");
app.MapControllers();
app.MapHealthChecks("/health");
app.MapGet("/api/status", () => Results.Ok(new
{
    service = "AEI.Api",
    status = "ok",
    time = DateTime.UtcNow
}));

// ===== Dados eleitorais (leitura pública) — cache-aside no Redis =====
static async Task<IResult> CachedJsonAsync<T>(IDistributedCache cache, string key, Func<Task<T>> factory, TimeSpan ttl)
{
    var cached = await cache.GetStringAsync(key);
    if (cached is not null) return Results.Content(cached, "application/json");

    var data = await factory();
    var json = JsonSerializer.Serialize(data);
    await cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = ttl
    });
    return Results.Content(json, "application/json");
}

app.MapGet("/api/provinces", async (AeiDbContext db, IDistributedCache cache) =>
    await CachedJsonAsync(cache, "aei:provinces",
        async () => await db.Provinces.OrderBy(p => p.Name).ToListAsync(),
        TimeSpan.FromMinutes(30)));

app.MapGet("/api/elections", async (AeiDbContext db, IDistributedCache cache) =>
    await CachedJsonAsync(cache, "aei:elections",
        async () => await db.Elections.OrderBy(e => e.Year).ToListAsync(),
        TimeSpan.FromMinutes(30)));

app.MapGet("/api/elections/{year}/results", async (int year, AeiDbContext db, IDistributedCache cache) =>
{
    var key = $"aei:results:{year}";
    var election = await db.Elections.FirstOrDefaultAsync(e => e.Year == year);
    if (election is null) return Results.NotFound();

    return await CachedJsonAsync(cache, key, async () =>
    {
        var results = await db.OfficialResults
            .Include(r => r.Candidate).ThenInclude(c => c!.Party)
            .Include(r => r.Province)
            .Where(r => r.ElectionId == election.Id)
            .ToListAsync();
        return new { election, results };
    }, TimeSpan.FromMinutes(5));
});

app.MapGet("/api/social-platforms", async (AeiDbContext db, IDistributedCache cache) =>
    await CachedJsonAsync(cache, "aei:social-platforms",
        async () => await db.SocialPlatforms.OrderBy(p => p.Name).ToListAsync(),
        TimeSpan.FromMinutes(30)));

// Sinais de atenção — o que o pipeline de ingestão produziu (agregado, não publicações brutas)
app.MapGet("/api/signals/attention", async (AeiDbContext db, IDistributedCache cache) =>
{
    var since = DateTime.UtcNow.AddDays(-7);
    return await CachedJsonAsync(cache, "aei:attention:7d",
        async () => await db.AttentionMetrics
            .Where(m => m.WindowStart >= since)
            .OrderByDescending(m => m.TotalEngagement)
            .Take(100)
            .ToListAsync(),
        TimeSpan.FromMinutes(5));
});

// Pipeline — estado da ingestão para o dashboard
app.MapGet("/api/pipeline/status", async (AeiDbContext db) =>
{
    var pubs = await db.SocialPublications.CountAsync();
    var analyses = await db.ContentAnalyses.CountAsync();
    var links = await db.PublicationEntityLinks.CountAsync();
    var runs = await db.CollectionRuns.OrderByDescending(r => r.StartedAt).Take(10).ToListAsync();
    return Results.Ok(new { publications = pubs, analyses, entityLinks = links, recentRuns = runs });
});

// Última previsão — run mais recente com estimativas e cenários
app.MapGet("/api/predictions/latest", async (AeiDbContext db) =>
{
    var run = await db.PredictionRuns
        .OrderByDescending(r => r.RunAt)
        .Include(r => r.Model)
        .FirstOrDefaultAsync();
    if (run is null) return Results.NotFound(new { error = "sem previsões ainda" });

    var estimates = await db.PredictionEstimates
        .Where(e => e.RunId == run.Id)
        .Include(e => e.Candidate)
        .OrderByDescending(e => e.PointEstimate)
        .ToListAsync();
    var scenarios = await db.PredictionScenarios
        .Where(s => s.RunId == run.Id).OrderByDescending(s => s.Probability).ToListAsync();

    return Results.Ok(new { run, estimates, scenarios });
});

// Sondagens — âncora de calibração das previsões
app.MapGet("/api/polls", async (AeiDbContext db, IDistributedCache cache) =>
    await CachedJsonAsync(cache, "aei:polls",
        async () => await db.PollingSurveys
            .OrderByDescending(s => s.FieldworkEnd)
            .Select(s => new {
                s.Id, s.Pollster, s.FieldworkStart, s.FieldworkEnd, s.SampleSize,
                s.Methodology, s.SourceReference,
                results = s.Results.Select(r => new {
                    r.Id, r.Percentage, r.MarginOfError,
                    candidate = r.Candidate != null ? r.Candidate.FullName : null,
                }).ToList(),
            }).ToListAsync(),
        TimeSpan.FromMinutes(15)));

// Providers de IA — admin vê a cadeia de fallback configurada
app.MapGet("/api/ai/providers", async (AeiDbContext db, IDistributedCache cache) =>
    await CachedJsonAsync(cache, "aei:ai-providers",
        async () => await db.AiProviders.OrderBy(p => p.Priority).ToListAsync(),
        TimeSpan.FromMinutes(1)));

// Frescura dos dados — transparência: quão actualizado está cada conjunto.
// Um observatório só é tão bom quanto a idade dos seus dados.
app.MapGet("/api/data/freshness", async (AeiDbContext db) =>
{
    var now = DateTime.UtcNow;
    var pubs = await db.SocialPublications
        .GroupBy(_ => 1)
        .Select(g => new { Count = g.Count(), Last = g.Max(p => (DateTime?)p.PublishedAt) })
        .FirstOrDefaultAsync();
    var docs = await db.Documents
        .GroupBy(_ => 1)
        .Select(g => new { Count = g.Count(), Last = g.Max(d => (DateTime?)d.CreatedAt) })
        .FirstOrDefaultAsync();
    var analyses = await db.ContentAnalyses
        .GroupBy(_ => 1)
        .Select(g => new { Count = g.Count(), Last = g.Max(a => (DateTime?)a.AnalyzedAt) })
        .FirstOrDefaultAsync();
    var results = await db.OfficialResults.CountAsync();
    var gaps = await db.ResearchAnswers.CountAsync(a =>
        a.Answer.StartsWith("Não encontrei") || a.Answer.Contains("Não encontrei informação"));

    static object Row(string name, long count, DateTime? last, DateTime now)
    {
        var ageH = last == null ? (double?)null : (now - last.Value).TotalHours;
        var stale = ageH == null ? "sem dados" : ageH > 24 * 7 ? "stale" : ageH > 24 ? "aging" : "fresh";
        var ageOut = ageH.HasValue ? Math.Round(ageH.Value, 1) : (double?)null;
        return new { dataset = name, records = count, lastUpdate = last, ageHours = ageOut, status = stale };
    }

    return Results.Ok(new
    {
        generatedAt = now,
        datasets = new[]
        {
            Row("publicações coletadas", pubs?.Count ?? 0, pubs?.Last, now),
            Row("documentos", docs?.Count ?? 0, docs?.Last, now),
            Row("análises NLP", analyses?.Count ?? 0, analyses?.Last, now),
            Row("resultados oficiais", results, null, now),
            Row("lacunas de conhecimento", gaps, null, now),
        },
        note = "resultados oficiais e lacunas não têm timestamp próprio — atualizam-se por ingestão curada",
    });
});

// Gateway de IA partilhado: qualquer serviço (nlp_worker, futuros workers)
// consome a MESMA cadeia AiProviders — budgets, telemetria e fallback
// ficam num só sítio. POST {prompt} → {text, provider}
app.MapPost("/api/ai/complete", async (AiCompleteRequest req, AeiDbContext db,
    IHttpClientFactory hf, IDistributedCache cache) =>
{
    var prompt = (req.Prompt ?? "").Trim();
    if (prompt.Length < 3) return Results.BadRequest(new { error = "prompt demasiado curto" });
    if (prompt.Length > 8000) return Results.BadRequest(new { error = "máximo 8000 caracteres" });
    var (text, provider) = await AiGateway.CompleteAsync(db, hf, cache, prompt);
    return text != null
        ? Results.Ok(new { text, provider })
        : Results.Json(new { error = "nenhum provider de IA disponível" }, statusCode: 503);
});

app.MapResearch();
app.MapCatalog();
app.MapAdminAuth();

app.MapPost("/api/demo/publish", async (IPublishEndpoint bus, ITopicProducer<DemoEventMessage> kafka, CancellationToken ct) =>
{
    var msg = new DemoTaskMessage
    {
        TaskId = Guid.NewGuid(),
        Payload = $"demo-{DateTime.UtcNow:O}",
        CorrelationId = Guid.NewGuid()
    };
    await bus.Publish(msg, ct);

    var evt = new DemoEventMessage
    {
        EventId = Guid.NewGuid(),
        CorrelationId = msg.CorrelationId,
        OccurredAt = DateTime.UtcNow,
        Payload = msg.Payload
    };
    await kafka.Produce(evt, ct);
    return Results.Accepted($"/api/demo/tasks/{msg.TaskId}", new { task = msg, @event = evt });
});

app.Run();
