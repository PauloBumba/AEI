using AEI.Api.Data;
using AEI.Api.Messaging;
using MassTransit;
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

app.MapPost("/api/demo/publish", async (IPublishEndpoint bus, CancellationToken ct) =>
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
    await bus.Publish(evt, ct);
    return Results.Accepted($"/api/demo/tasks/{msg.TaskId}", new { task = msg, @event = evt });
});

app.Run();
