using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.Domain.Common.Events;
using AEI.Domain.Entities;
using AEI.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Services;

/// <summary>
/// Escreve o domain event no Outbox na mesma transação do SaveChanges.
/// Usa DbContext genérico + Set&lt;OutboxMessage&gt;() para servir qualquer
/// contexto que modele a entidade (AeiDbContext em produção, contextos de
/// teste).
/// </summary>
public class DomainEventService : IDomainEventService
{
    private readonly DbContext _context;
    private readonly ICurrentCorrelation? _correlation;

    public DomainEventService(DbContext context, ICurrentCorrelation? correlation = null)
    {
        _context = context;
        _correlation = correlation;
    }

    public async Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), OutboxJson.Options);

        var outboxMessage = new OutboxMessage(
            domainEvent.EventType,
            payload,
            domainEvent.OccurredAt,
            correlationId: _correlation?.Id);

        await _context.Set<OutboxMessage>().AddAsync(outboxMessage, cancellationToken);
    }
}
