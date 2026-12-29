using AEI.Application.Common.Interfaces;
using AEI.BuildingBlocks.Domain;
using AEI.Domain.Entities;
using AEI.Domain.Events;
using AEI.Infrastructure.Messaging;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using AEI.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Messaging;

/// <summary>
/// Pipeline Outbox/Inbox fim-a-fim contra PostgreSQL real:
/// aggregate → domain event → OutboxMessage (mesma transação) →
/// OutboxDispatcher → IEventBus → ProcessedAt + idempotência Inbox.
/// </summary>
public sealed class OutboxPipelineIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    private ServiceProvider _services = null!;
    private string ConnectionString => _postgres.GetConnectionString();

    private readonly FakeEventBus _eventBus = new();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        BuildServices();
        using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private IServiceScope CreateScope() => _services.CreateScope();

    private async Task CleanAsync()
    {
        using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
        await db.OutboxMessages.ExecuteDeleteAsync();
        await db.ProcessedMessages.ExecuteDeleteAsync();
        await db.TestAggregates.ExecuteDeleteAsync();
    }

    private void ResetEventBus()
    {
        _eventBus.Published.Clear();
        _eventBus.ThrowOnPublish = false;
    }

    private void BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddDbContext<TestEventDbContext>(options =>
            options.UseNpgsql(ConnectionString));
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<TestEventDbContext>());
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<TestEventDbContext>());

        // Mesmo scan do AddInfrastructure: Application (handlers) +
        // Infrastructure (OutboxDispatchHandler open generic).
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AEI.Application.Common.AeiRoles).Assembly,
            typeof(AEI.Infrastructure.Services.DependencyInjection).Assembly));

        services.AddScoped<IDomainEventService, DomainEventService>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddSingleton<IEventBus>(_eventBus);

        _services = services.BuildServiceProvider();
    }

    [Fact]
    public async Task DomainEvent_Becomes_OutboxMessage_In_Same_Transaction()
    {
        ResetEventBus();
        await CleanAsync();

        var userId = Guid.NewGuid();
        using (var scope = CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
            var aggregate = new TestAggregate();
            aggregate.RegisterUser(userId, "eleitor@aei.test");
            db.TestAggregates.Add(aggregate);
            await db.SaveChangesAsync();
        }

        using (var scope = CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
            var message = Assert.Single(await db.OutboxMessages.ToListAsync());
            Assert.Equal("UserRegisteredDomainEvent", message.EventType);
            Assert.Null(message.ProcessedAt);
            Assert.Contains("eleitor@aei.test", message.Payload);
            Assert.Equal(userId.ToString(),
                System.Text.Json.JsonDocument.Parse(message.Payload)
                    .RootElement.GetProperty("UserId").GetString());
        }
    }

    [Fact]
    public async Task Dispatcher_Publishes_To_EventBus_And_Marks_Processed()
    {
        ResetEventBus();
        await CleanAsync();

        using (var scope = CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
            var aggregate = new TestAggregate();
            aggregate.RegisterUser(Guid.NewGuid(), "candidato@aei.test");
            db.TestAggregates.Add(aggregate);
            await db.SaveChangesAsync();
        }

        using (var scope = CreateScope())
        {
            var dispatcher = new OutboxDispatcher(
                scope.ServiceProvider.GetRequiredService<IOutboxRepository>(),
                _eventBus,
                scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                NullLogger<OutboxDispatcher>.Instance);

            var dispatched = await dispatcher.DispatchBatchAsync(50);
            Assert.Equal(1, dispatched);
        }

        Assert.Single(_eventBus.Published);
        var published = Assert.IsType<UserRegisteredDomainEvent>(_eventBus.Published[0].Message);
        Assert.Equal("candidato@aei.test", published.Email);
        Assert.NotEqual(Guid.Empty, published.EventId);

        using (var scope = CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
            var message = Assert.Single(await db.OutboxMessages.ToListAsync());
            Assert.NotNull(message.ProcessedAt);
            Assert.Null(message.Error);
        }
    }

    [Fact]
    public async Task Inbox_Store_Is_Idempotent_Per_Event_And_Consumer()
    {
        ResetEventBus();
        await CleanAsync();
        var eventId = Guid.NewGuid();

        using (var scope = CreateScope())
        {
            var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
            Assert.True(await inbox.TryMarkProcessedAsync(eventId, "test-consumer"));
            Assert.False(await inbox.TryMarkProcessedAsync(eventId, "test-consumer"));
            Assert.True(await inbox.TryMarkProcessedAsync(eventId, "other-consumer"));
        }
    }

    [Fact]
    public async Task Failed_Dispatch_Increments_Retry_And_Keeps_Pending()
    {
        ResetEventBus();
        await CleanAsync();
        _eventBus.ThrowOnPublish = true;

        using (var scope = CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
            var aggregate = new TestAggregate();
            aggregate.RegisterUser(Guid.NewGuid(), "falha@aei.test");
            db.TestAggregates.Add(aggregate);
            await db.SaveChangesAsync();
        }

        using (var scope = CreateScope())
        {
            var dispatcher = new OutboxDispatcher(
                scope.ServiceProvider.GetRequiredService<IOutboxRepository>(),
                _eventBus,
                scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                NullLogger<OutboxDispatcher>.Instance);

            var dispatched = await dispatcher.DispatchBatchAsync(50);
            Assert.Equal(0, dispatched);
        }

        using (var scope = CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestEventDbContext>();
            var message = Assert.Single(await db.OutboxMessages.ToListAsync());
            Assert.Null(message.ProcessedAt);
            Assert.Equal(1, message.RetryCount);
            Assert.NotNull(message.Error);
        }
    }

    private sealed class FakeEventBus : IEventBus
    {
        public List<(object Message, Type Type, string? CorrelationId)> Published { get; } = [];
        public bool ThrowOnPublish { get; set; }

        public Task PublishAsync(object message, Type messageType, CancellationToken cancellationToken = default, string? correlationId = null)
        {
            if (ThrowOnPublish)
                throw new InvalidOperationException("broker indisponível");

            Published.Add((message, messageType, correlationId));
            return Task.CompletedTask;
        }
    }
}
