using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// IPipelineTasks sobre RabbitMQ — envia tasks diretamente para a fila
/// (`queue:&lt;nome&gt;`), não para exchanges: as task queues são
/// competing consumers, não pub/sub (EVENT_DRIVEN_ARCHITECTURE §3).
/// </summary>
public sealed class RabbitMqPipelineTasks(ISendEndpointProvider sendEndpointProvider)
    : IPipelineTasks
{
    public async Task EnqueuePublicationValidationAsync(
        int publicationId, string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.IngestValidate}"));
        await endpoint.Send(new PublicationValidateTask
        {
            PublicationId = publicationId,
            CorrelationId = correlationId,
        }, cancellationToken);
    }

    public async Task EnqueueTerritoryResolutionAsync(
        int publicationId, string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.TerritoryResolve}"));
        await endpoint.Send(new TerritoryResolveTask
        {
            PublicationId = publicationId,
            CorrelationId = correlationId,
        }, cancellationToken);
    }

    public async Task EnqueueAttentionAggregationAsync(
        DateTime windowStart, DateTime windowEnd,
        string? correlationId = null, CancellationToken cancellationToken = default)
    {
        var endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.AnalyticsAggregate}"));
        await endpoint.Send(new AnalyticsAggregateTask
        {
            WindowStart = windowStart,
            WindowEnd = windowEnd,
            CorrelationId = correlationId,
        }, cancellationToken);
    }

    public async Task EnqueueNlpAnalysisAsync(
        int publicationId, string analysisType,
        string? correlationId = null, CancellationToken cancellationToken = default)
    {
        var queue = analysisType switch
        {
            NlpAnalyzeTask.Entities => TaskQueues.NlpEntities,
            NlpAnalyzeTask.Sentiment => TaskQueues.NlpSentiment,
            NlpAnalyzeTask.Topics => TaskQueues.NlpTopics,
            _ => throw new ArgumentException(
                $"analysisType desconhecido: '{analysisType}'"),
        };
        var endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{queue}"));
        await endpoint.Send(new NlpAnalyzeTask
        {
            PublicationId = publicationId,
            AnalysisType = analysisType,
            CorrelationId = correlationId,
        }, cancellationToken);
    }

    public async Task EnqueueEmbedIndexAsync(
        string ownerType, int ownerId,
        string? correlationId = null, CancellationToken cancellationToken = default)
    {
        var endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.EmbedIndex}"));
        await endpoint.Send(new EmbedIndexTask
        {
            OwnerType = ownerType,
            OwnerId = ownerId,
            CorrelationId = correlationId,
        }, cancellationToken);
    }

    public async Task EnqueuePredictionRunAsync(
        int electionYear, string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{TaskQueues.PredictRun}"));
        await endpoint.Send(new PredictRunTask
        {
            ElectionYear = electionYear,
            CorrelationId = correlationId,
        }, cancellationToken);
    }
}

/// <summary>
/// IPipelineTasks nulo — usado quando `Messaging:Enabled` está off
/// (dev/testes sem broker). Registado por defeito em AddInfrastructure;
/// o RabbitMqPipelineTasks substitui-o quando o adapter está ligado.
/// </summary>
public sealed class NullPipelineTasks(ILogger<NullPipelineTasks> logger) : IPipelineTasks
{
    public Task EnqueuePublicationValidationAsync(
        int publicationId, string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "PipelineTasks desligado — validação da publicação {PublicationId} não enfileirada",
            publicationId);
        return Task.CompletedTask;
    }

    public Task EnqueueTerritoryResolutionAsync(
        int publicationId, string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "PipelineTasks desligado — resolução territorial da publicação {PublicationId} não enfileirada",
            publicationId);
        return Task.CompletedTask;
    }

    public Task EnqueueAttentionAggregationAsync(
        DateTime windowStart, DateTime windowEnd,
        string? correlationId = null, CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "PipelineTasks desligado — agregação [{Start:o},{End:o}) não enfileirada",
            windowStart, windowEnd);
        return Task.CompletedTask;
    }

    public Task EnqueueNlpAnalysisAsync(
        int publicationId, string analysisType,
        string? correlationId = null, CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "PipelineTasks desligado — análise NLP '{Type}' da publicação {PublicationId} não enfileirada",
            analysisType, publicationId);
        return Task.CompletedTask;
    }

    public Task EnqueueEmbedIndexAsync(
        string ownerType, int ownerId,
        string? correlationId = null, CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "PipelineTasks desligado — embed.index {OwnerType}/{OwnerId} não enfileirado",
            ownerType, ownerId);
        return Task.CompletedTask;
    }

    public Task EnqueuePredictionRunAsync(
        int electionYear, string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "PipelineTasks desligado — predict.run ({Year}) não enfileirado",
            electionYear);
        return Task.CompletedTask;
    }
}
