using AEI.Domain.Common.Events;

namespace AEI.Domain.Events;

/// <summary>
/// Resultados oficiais publicados (nova versão) — ponto de integração
/// para consumidores futuros (cache invalidation, notificações, models).
/// Publicado uma vez por lote de ingestão, na mesma transação dos dados
/// (outbox). Convenção: AEI.Domain.Events para o OutboxDispatcher
/// resolver por nome.
/// </summary>
public sealed class ResultPublishedDomainEvent : DomainEvent
{
    public ResultPublishedDomainEvent(int electionId, string resultVersion, int rowsPublished)
    {
        ElectionId = electionId;
        ResultVersion = resultVersion;
        RowsPublished = rowsPublished;
    }

    public int ElectionId { get; }
    /// <summary>Versão da publicação: provisorio|definitivo|retificado.</summary>
    public string ResultVersion { get; }
    public int RowsPublished { get; }
    public override string EventType => nameof(ResultPublishedDomainEvent);
}
