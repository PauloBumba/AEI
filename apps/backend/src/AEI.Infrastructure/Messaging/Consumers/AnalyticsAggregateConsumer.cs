using AEI.Application.Common.Interfaces;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Worker `aei.analytics.aggregate` — recomputa os AttentionMetric de
/// uma janela [WindowStart, WindowEnd) (EVENT_DRIVEN_ARCHITECTURE §3,
/// "Worker analytics").
///
/// Escopos (§9 AttentionMetric):
/// - `national` — sempre escrito, mesmo com zero publicações
///   (vazio honesto);
/// - `province` — por MentionTerritoryLink (só geografia COM
///   evidência — nunca ProvinceGuess directo);
/// - `entity` — por PublicationEntityLink (candidate|party|topic…).
///
/// Engagement = likes+shares+views+comments. SentimentScore fica
/// null: sentimento estruturado só existe quando os workers NLP
/// (`aei.nlp.sentiment`) escreverem scores — nunca inventado.
///
/// Recompute: apaga as métricas da janela exacta e reinsere — dado
/// derivado, idempotente por construção. Janela inválida
/// (end &lt;= start) → ArgumentException → DLQ.
/// </summary>
public sealed class AnalyticsAggregateConsumer(
    IAnalyticsStore store,
    IInboxStore inbox,
    ILogger<AnalyticsAggregateConsumer> logger)
    : IConsumer<AnalyticsAggregateTask>
{
    public const string ConsumerName = "analytics-aggregate";

    public async Task Consume(ConsumeContext<AnalyticsAggregateTask> context)
    {
        var task = context.Message;
        if (task.WindowEnd <= task.WindowStart)
            throw new ArgumentException(
                $"AnalyticsAggregateTask com janela inválida: [{task.WindowStart:o}, {task.WindowEnd:o})");

        if (!await inbox.TryMarkProcessedAsync(
                task.TaskId, ConsumerName, context.CancellationToken))
        {
            logger.LogDebug(
                "AnalyticsAggregate: task {TaskId} já processada", task.TaskId);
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
        AnalyticsAggregateTask task, CancellationToken cancellationToken = default)
    {
        var publications = await store.GetPublicationsAsync(
            task.WindowStart, task.WindowEnd, cancellationToken);
        var byId = publications.ToDictionary(p => p.Id);

        var publicationIds = publications.Select(p => p.Id).ToList();
        var territoryLinks = publicationIds.Count == 0
            ? []
            : await store.GetTerritoryLinksAsync(publicationIds, cancellationToken);
        var entityLinks = publicationIds.Count == 0
            ? []
            : await store.GetEntityLinksAsync(publicationIds, cancellationToken);

        var metrics = new List<AttentionMetric>
        {
            // National — sempre, mesmo vazio (janela sem atenção = 0 honesto).
            new("national", task.WindowStart, task.WindowEnd,
                publications.Count, publications.Sum(p => p.Engagement)),
        };

        foreach (var group in territoryLinks.GroupBy(t => t.ProvinceCode))
        {
            var ids = group.Select(t => t.PublicationId).Distinct().ToList();
            metrics.Add(new AttentionMetric(
                "province", task.WindowStart, task.WindowEnd,
                ids.Count, ids.Sum(id => byId[id].Engagement),
                provinceCode: group.Key));
        }

        foreach (var group in entityLinks.GroupBy(e => (e.EntityType, e.EntityReference)))
        {
            var ids = group.Select(e => e.PublicationId).Distinct().ToList();
            metrics.Add(new AttentionMetric(
                "entity", task.WindowStart, task.WindowEnd,
                ids.Count, ids.Sum(id => byId[id].Engagement),
                entityType: group.Key.EntityType,
                entityReference: group.Key.EntityReference));
        }

        var deleted = await store.DeleteMetricsAsync(
            task.WindowStart, task.WindowEnd, cancellationToken);
        store.AddMetrics(metrics);
        await store.SaveAsync(cancellationToken);

        logger.LogInformation(
            "AnalyticsAggregate: janela [{Start:o},{End:o}) → {Metrics} métricas "
            + "({Publications} publicações, {Deleted} substituídas)",
            task.WindowStart, task.WindowEnd, metrics.Count,
            publications.Count, deleted);
    }
}
