using AEI.Application.Common.Interfaces;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Application.Signals.Ports;
using AEI.Domain.Knowledge;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Worker `aei.ingest.validate` — triagem automática da publicação
/// ingerida (EVENT_DRIVEN_ARCHITECTURE §3, "Worker data"). Verifica
/// campos estruturais e regista um ValidationRecord
/// (entityType="publication") que alimenta a fila editorial
/// (/api/v1/validations, Admin|Operator).
///
/// - Publicação inexistente → skip honesto (nada a validar);
/// - Já validada → skip (HasValidationAsync — replay não duplica);
/// - Sem texto nem descrição, ou content_type fora do catálogo →
///   "needs_review" com notas; caso contrário "approved".
/// - Idempotência Inbox por TaskId; falha liberta o claim para retry.
/// </summary>
public sealed class PublicationValidateConsumer(
    IPublicationValidationStore store,
    IInboxStore inbox,
    IPipelineTasks tasks,
    ILogger<PublicationValidateConsumer> logger)
    : IConsumer<PublicationValidateTask>
{
    public const string ConsumerName = "publication-validate";

    private static readonly HashSet<string> KnownContentTypes =
        new(StringComparer.Ordinal) { "post", "video", "comment", "reply" };

    public async Task Consume(ConsumeContext<PublicationValidateTask> context)
    {
        var task = context.Message;
        if (task.PublicationId <= 0)
            throw new ArgumentException(
                $"PublicationValidateTask com PublicationId inválido: {task.PublicationId}");

        if (!await inbox.TryMarkProcessedAsync(
                task.TaskId, ConsumerName, context.CancellationToken))
        {
            logger.LogDebug(
                "PublicationValidate: task {TaskId} já processada", task.TaskId);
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
        PublicationValidateTask task, CancellationToken cancellationToken = default)
    {
        var publication = await store.GetPublicationAsync(
            task.PublicationId, cancellationToken);
        if (publication == null)
        {
            logger.LogWarning(
                "PublicationValidate: publicação {PublicationId} não existe — ignorado",
                task.PublicationId);
            return;
        }

        if (await store.HasValidationAsync(publication.Id, cancellationToken))
        {
            logger.LogDebug(
                "PublicationValidate: publicação {PublicationId} já validada",
                publication.Id);
            return;
        }

        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(publication.TextContent)
            && string.IsNullOrWhiteSpace(publication.Description))
            issues.Add("sem texto nem descrição");
        if (!KnownContentTypes.Contains(publication.ContentType))
            issues.Add($"content_type '{publication.ContentType}' fora do catálogo");

        var status = issues.Count == 0 ? "approved" : "needs_review";
        var notes = issues.Count == 0
            ? "Validação automática: campos estruturais ok"
            : $"Validação automática: {string.Join("; ", issues)}";

        store.AddValidation(new ValidationRecord(
            "publication", publication.Id, DateTime.UtcNow,
            status: status, reviewer: null, notes: notes));
        await store.SaveAsync(cancellationToken);

        logger.LogInformation(
            "PublicationValidate: publicação {PublicationId} → {Status}",
            publication.Id, status);

        // Pipeline §1: validação → workers NLP (entidades, sentimento,
        // temas). Corre também quando já validada? Não — os skips
        // acima retornam antes; replay da task re-escreve? Não:
        // HasValidationAsync salta. O fan-out acontece só no caminho
        // de escrita — tasks NLP têm a sua própria idempotência.
        await tasks.EnqueueNlpAnalysisAsync(
            publication.Id, NlpAnalyzeTask.Entities, task.CorrelationId, cancellationToken);
        await tasks.EnqueueNlpAnalysisAsync(
            publication.Id, NlpAnalyzeTask.Sentiment, task.CorrelationId, cancellationToken);
        await tasks.EnqueueNlpAnalysisAsync(
            publication.Id, NlpAnalyzeTask.Topics, task.CorrelationId, cancellationToken);
        await tasks.EnqueueEmbedIndexAsync(
            EmbedIndexTask.Publication, publication.Id,
            task.CorrelationId, cancellationToken);
    }
}
