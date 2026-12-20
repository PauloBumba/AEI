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
    return Results.Accepted($"/api/demo/tasks/{msg.TaskId}", msg);
});

app.Run();
