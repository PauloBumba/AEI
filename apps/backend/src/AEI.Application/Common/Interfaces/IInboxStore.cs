namespace AEI.Application.Common.Interfaces;

public interface IInboxStore
{
    /// <summary>
    /// Tenta marcar (eventId, consumer) como processado. Devolve false se já
    /// foi processado — o consumer deve saltar o manuseamento.
    /// </summary>
    Task<bool> TryMarkProcessedAsync(
        Guid eventId,
        string consumer,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Liberta o claim de (eventId, consumer) — usado quando o
    /// processamento falha depois do claim, para o retry do broker
    /// poder reprocessar em vez de saltar o evento.
    /// </summary>
    Task ReleaseAsync(
        Guid eventId,
        string consumer,
        CancellationToken cancellationToken = default);
}
