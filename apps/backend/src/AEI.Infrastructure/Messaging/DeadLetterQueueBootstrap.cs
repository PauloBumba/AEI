using AEI.Application.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// Declara as filas DLQ `aei.dlq.&lt;fila&gt;` no arranque (EVENT_
/// DRIVEN_ARCHITECTURE §4). Necessário porque o DeadLetterFilter
/// publica com `queue:&lt;dlq&gt;` — o default exchange do RabbitMQ
/// descarta silenciosamente mensagens para filas inexistentes.
///
/// As DLQs NÃO têm consumers: são parqueamento para inspeção e replay
/// manual (durable). Só corre quando Messaging está ligado.
/// </summary>
public sealed class DeadLetterQueueBootstrap(
    IConfiguration configuration,
    ILogger<DeadLetterQueueBootstrap> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var rabbitMq = configuration.GetConnectionString("RabbitMq")
            ?? configuration["Messaging:RabbitMq"];
        if (string.IsNullOrWhiteSpace(rabbitMq))
            return;

        var queues = new[]
        {
            TaskQueues.IngestValidate, TaskQueues.NlpEntities,
            TaskQueues.NlpSentiment, TaskQueues.NlpTopics,
            TaskQueues.EmbedIndex, TaskQueues.TerritoryResolve,
            TaskQueues.AnalyticsAggregate, TaskQueues.PredictRun,
        }.Select(TaskQueues.DeadLetterQueue).ToArray();

        try
        {
            var factory = new ConnectionFactory { Uri = new Uri(rabbitMq) };
            await using var connection = await factory.CreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);
            foreach (var queue in queues)
            {
                await channel.QueueDeclareAsync(
                    queue: queue, durable: true, exclusive: false,
                    autoDelete: false, arguments: null, passive: false,
                    cancellationToken: cancellationToken);
            }
            logger.LogInformation(
                "DeadLetterQueueBootstrap: {Count} filas DLQ declaradas", queues.Length);
        }
        catch (Exception exception)
        {
            // Não derruba o arranque — o broker pode ainda não estar
            // pronto; o publish DLQ fica pendente até à próxima tentativa.
            logger.LogWarning(exception,
                "DeadLetterQueueBootstrap: falha ao declarar filas DLQ");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
