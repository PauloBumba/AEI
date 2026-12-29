using System.Text.Json;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// DLQ por task queue (EVENT_DRIVEN_ARCHITECTURE §4: "schema inválido →
/// DLQ `aei.dlq.&lt;fila&gt;` + métrica + alerta; nunca bloquear a fila").
///
/// Registado FORA do UseMessageRetry: só vê a falha depois dos retries
/// esgotados. Em vez do `_error` genérico do MassTransit, envia um
/// DeadLetterEnvelope para `queue:aei.dlq.&lt;fila-origem&gt;` e engole a
/// exceção → a mensagem é ACKed na DLQ e a fila principal nunca trava.
/// O envelope guarda o payload original serializado para replay.
/// </summary>
public sealed class DeadLetterFilter(ILogger<DeadLetterFilter> logger) : IFilter<ConsumeContext>
{
    public string ProbeId => "aei-dead-letter";

    public void Probe(ProbeContext context) { }

    public async Task Send(ConsumeContext context, IPipe<ConsumeContext> next)
    {
        try
        {
            await next.Send(context);
            return;
        }
        catch (Exception exception)
        {
            var queue = QueueName(context);
            var dlq = TaskQueues.DeadLetterQueue(queue);
            var message = ExtractMessage(context);

            string? payloadJson = null;
            try
            {
                if (message != null)
                    payloadJson = JsonSerializer.Serialize(message, message.GetType());
            }
            catch (Exception serializationError)
            {
                logger.LogWarning(serializationError,
                    "DeadLetter: payload de {Queue} não serializável", queue);
            }

            try
            {
                var endpoint = await context.GetSendEndpoint(
                    new Uri($"queue:{dlq}"));
                await endpoint.Send(new DeadLetterEnvelope
                {
                    EventId = Guid.NewGuid().ToString(),
                    OccurredAt = DateTime.UtcNow,
                    CorrelationId = context.CorrelationId?.ToString(),
                    Queue = queue,
                    MessageType = message?.GetType().Name ?? "unknown",
                    Error = $"{exception.GetType().Name}: {exception.Message}",
                    PayloadJson = payloadJson,
                });
            }
            catch (Exception sendError)
            {
                // Sem DLQ não se engole o erro — propaga para o _error
                // genérico do MassTransit (rede de segurança).
                logger.LogError(sendError,
                    "DeadLetter: falha ao publicar em {Dlq} — a propagar", dlq);
                throw;
            }

            logger.LogError(exception,
                "DeadLetter: mensagem de {Queue} movida para {Dlq} após retries",
                queue, dlq);
        }
    }

    /// <summary>
    /// ConsumeContext não expõe Message não-genérico no MT 8.3 — tenta os
    /// contratos de task conhecidos (catálogo em TaskQueues). Tipo novo
    /// de task → adicionar aqui.
    /// </summary>
    private static object? ExtractMessage(ConsumeContext context)
    {
        if (context.TryGetMessage<PublicationValidateTask>(out var task))
            return task;
        if (context.TryGetMessage<TerritoryResolveTask>(out var territory))
            return territory;
        if (context.TryGetMessage<AnalyticsAggregateTask>(out var analytics))
            return analytics;
        if (context.TryGetMessage<NlpAnalyzeTask>(out var nlp))
            return nlp;
        if (context.TryGetMessage<EmbedIndexTask>(out var embed))
            return embed;
        if (context.TryGetMessage<PredictRunTask>(out var predict))
            return predict;
        return null;
    }

    /// <summary>Nome da fila de origem — último segmento do InputAddress AMQP.</summary>
    private static string QueueName(ConsumeContext context)
    {
        var path = context.ReceiveContext.InputAddress?.AbsolutePath?.Trim('/') ?? "";
        var index = path.LastIndexOf('/');
        return index >= 0 ? path[(index + 1)..] : path;
    }
}
