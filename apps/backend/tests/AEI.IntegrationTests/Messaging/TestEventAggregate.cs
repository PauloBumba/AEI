using AEI.Domain.Common.Entities;
using AEI.Domain.Entities;
using AEI.Domain.Events;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AEI.IntegrationTests.Messaging;

/// <summary>
/// Aggregate mínimo para provar o pipeline de eventos — vive só no projeto
/// de teste, não entra no modelo de produção.
/// </summary>
public sealed class TestAggregate : AggregateRoot
{
    public void RegisterUser(Guid userId, string email)
        => RaiseDomainEvent(new UserRegisteredDomainEvent(userId, email));
}

/// <summary>
/// DbContext de teste com as mesmas peças do AeiDbContext (Outbox/Processed)
/// + o aggregate de teste. DispatchDomainEventsAsync é genérico — serve
/// qualquer DbContext.
/// </summary>
public sealed class TestEventDbContext : DbContext, AEI.BuildingBlocks.Domain.IUnitOfWork
{
    private readonly IMediator? _mediator;

    public TestEventDbContext(DbContextOptions<TestEventDbContext> options, IMediator? mediator = null)
        : base(options)
    {
        _mediator = mediator;
    }

    public DbSet<TestAggregate> TestAggregates => Set<TestAggregate>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestAggregate>().ToTable("test_aggregates");
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AEI.Infrastructure.Persistence.AeiDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (_mediator != null)
            await _mediator.DispatchDomainEventsAsync(this);

        return await base.SaveChangesAsync(cancellationToken);
    }
}
