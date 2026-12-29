using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.Application.Knowledge.Ports;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Domain.Knowledge;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Worker `aei.embed.index` — embeddings semânticos via IA
/// (EVENT_DRIVEN_ARCHITECTURE §3, "Worker IA"). Carrega o texto do
/// owner (document|publication), chama IAiGateway.EmbedAsync e grava
/// TextEmbedding (vetor JSON + modelo — proveniência para
/// reprodutibilidade; sem pgvector — coseno em memória, escala MVP).
///
/// - OwnerType fora do catálogo / OwnerId inválido → DLQ;
/// - Owner inexistente ou sem texto → skip honesto;
/// - Já existe TextEmbedding do owner → skip (dedup — re-embed com
///   novo modelo é decisão editorial futura);
/// - EmbedAsync sem provider → skip honesto (Vector null);
/// - Idempotência Inbox por TaskId; falha liberta o claim.
/// </summary>
public sealed class EmbedIndexConsumer(
    IEmbedIndexStore store,
    IAiGateway ai,
    IInboxStore inbox,
    ILogger<EmbedIndexConsumer> logger)
    : IConsumer<EmbedIndexTask>
{
    public const string ConsumerName = "embed-index";

    private static readonly HashSet<string> OwnerTypes = new(StringComparer.Ordinal)
        { EmbedIndexTask.Document, EmbedIndexTask.Publication };

    public async Task Consume(ConsumeContext<EmbedIndexTask> context)
    {
        var task = context.Message;
        if (task.OwnerId <= 0 || !OwnerTypes.Contains(task.OwnerType))
            throw new ArgumentException(
                $"EmbedIndexTask inválida: OwnerType='{task.OwnerType}', OwnerId={task.OwnerId}");

        if (!await inbox.TryMarkProcessedAsync(
                task.TaskId, ConsumerName, context.CancellationToken))
        {
            logger.LogDebug("EmbedIndex: task {TaskId} já processada", task.TaskId);
            return;
        }

        try
        {
            await ProcessAsync(task, context.CancellationToken);
        }
        catch
        {
            await inbox.ReleaseAsync(task.TaskId, ConsumerName, context.CancellationToken);
            throw;
        }
    }

    /// <summary>Núcleo testável sem broker.</summary>
    public async Task ProcessAsync(
        EmbedIndexTask task, CancellationToken cancellationToken = default)
    {
        var text = await store.LoadOwnerTextAsync(
            task.OwnerType, task.OwnerId, cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            logger.LogWarning(
                "EmbedIndex: owner {OwnerType}/{OwnerId} não existe ou sem texto — ignorado",
                task.OwnerType, task.OwnerId);
            return;
        }

        if (await store.HasEmbeddingAsync(task.OwnerType, task.OwnerId, cancellationToken))
        {
            logger.LogDebug(
                "EmbedIndex: owner {OwnerType}/{OwnerId} já tem embedding",
                task.OwnerType, task.OwnerId);
            return;
        }

        var result = await ai.EmbedAsync(text, cancellationToken);
        if (result.Vector == null)
        {
            logger.LogWarning(
                "EmbedIndex: IA sem embedding para {OwnerType}/{OwnerId} — sem provider",
                task.OwnerType, task.OwnerId);
            return;
        }

        store.AddEmbedding(new TextEmbedding(
            task.OwnerType, task.OwnerId, result.Model,
            JsonSerializer.Serialize(result.Vector), DateTime.UtcNow));
        await store.SaveAsync(cancellationToken);

        logger.LogInformation(
            "EmbedIndex: {OwnerType}/{OwnerId} indexado ({Model}, {Dims} dims)",
            task.OwnerType, task.OwnerId, result.Model, result.Vector.Length);
    }
}
