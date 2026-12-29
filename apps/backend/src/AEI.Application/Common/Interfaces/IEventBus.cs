namespace AEI.Application.Common.Interfaces;

/// <summary>
/// Porta de transporte de eventos de integração. A implementação actual é
/// transitória (log); o adapter MassTransit/RabbitMQ — o AEI já tem broker
/// no compose — entra com o primeiro consumer real.
/// </summary>
public interface IEventBus
{
    /// <param name="correlationId">
    /// Vira header da mensagem, para o consumer logar sob o mesmo id da
    /// requisição que originou o evento.
    /// </param>
    Task PublishAsync(object message, Type messageType, CancellationToken cancellationToken = default, string? correlationId = null);
}
