using AEI.Api.Domain;
using AEI.Api.Messaging;
using MassTransit;
using MassTransit.KafkaIntegration;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!, name: "postgres");

var app = builder.Build();

// Seed inicial (dev): províncias, eleições, plataformas. Migrations chegam na Entrega seguinte.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
    await db.Database.EnsureCreatedAsync();
    await SeedData.SeedAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthChecks("/health");
app.MapGet("/api/status", () => Results.Ok(new
{
    service = "AEI.Api",
    status = "ok",
    time = DateTime.UtcNow
}));

// ===== Dados eleitorais (leitura pública) =====
app.MapGet("/api/provinces", async (AeiDbContext db) =>
    Results.Ok(await db.Provinces.OrderBy(p => p.Name).ToListAsync()));

app.MapGet("/api/elections", async (AeiDbContext db) =>
    Results.Ok(await db.Elections.OrderBy(e => e.Year).ToListAsync()));

app.MapGet("/api/elections/{year}/results", async (int year, AeiDbContext db) =>
{
    var election = await db.Elections.FirstOrDefaultAsync(e => e.Year == year);
    if (election is null) return Results.NotFound();
    var results = await db.OfficialResults
        .Include(r => r.Candidate).ThenInclude(c => c!.Party)
        .Include(r => r.Province)
        .Where(r => r.ElectionId == election.Id)
        .ToListAsync();
    return Results.Ok(new { election, results });
});

app.MapGet("/api/social-platforms", async (AeiDbContext db) =>
    Results.Ok(await db.SocialPlatforms.OrderBy(p => p.Name).ToListAsync()));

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
