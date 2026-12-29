using AEI.Application.Common.Interfaces;
using AEI.Application.Messaging;
using AEI.Application.Signals.Contracts;
using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Primeiro consumer real do AEI — ingestão Kafka (`aei.social.raw.v1`,
/// eventos `SocialContent.Collected.v1` dos coletores Python).
///
/// Garantias (EVENT_DRIVEN_ARCHITECTURE §4/§6):
/// - Idempotência por Inbox (eventId + consumer) com Release em falha,
///   para o retry do broker reprocessar em vez de saltar;
/// - Dedup de negócio por ContentHash / (plataforma, external_id) —
///   replay "pelo menos uma vez" não duplica publicações;
/// - Versões de contrato desconhecidas são ignoradas, não quebram;
/// - Payload inválido ou plataforma desconhecida → log + skip
///   (DLQ dedicada entra com o primeiro alerta operacional).
/// </summary>
public sealed class SocialContentCollectedConsumer(
    ISocialIngestionStore store,
    IInboxStore inbox,
    IPipelineTasks tasks,
    ILogger<SocialContentCollectedConsumer> logger)
    : IConsumer<SocialContentCollectedEnvelope>
{
    public const string ConsumerName = "social-content-ingest";
    private const string SupportedVersionPrefix = "1.";

    public Task Consume(ConsumeContext<SocialContentCollectedEnvelope> context)
        => ProcessAsync(context.Message, context.CancellationToken);

    /// <summary>Núcleo testável sem MassTransit — Consume delega aqui.</summary>
    public async Task ProcessAsync(
        SocialContentCollectedEnvelope envelope, CancellationToken cancellationToken = default)
    {
        if (!envelope.EventVersion?.StartsWith(SupportedVersionPrefix) ?? true)
        {
            logger.LogWarning(
                "SocialContentCollected: versão não suportada '{Version}' — ignorado",
                envelope.EventVersion);
            return;
        }

        var payload = envelope.Payload;
        if (payload?.Platform is not { Length: > 0 } platform
            || payload.ExternalContentId is not { Length: > 0 } externalId)
        {
            logger.LogWarning(
                "SocialContentCollected: payload inválido (platform/external_content_id em falta) — ignorado");
            return;
        }

        var eventId = Guid.TryParse(envelope.EventId, out var id) ? id : Guid.Empty;
        if (eventId != Guid.Empty
            && !await inbox.TryMarkProcessedAsync(eventId, ConsumerName, cancellationToken))
        {
            logger.LogDebug("SocialContentCollected: eventId {EventId} já processado", eventId);
            return;
        }

        try
        {
            await IngestAsync(platform.Trim().ToLowerInvariant(), externalId.Trim(),
                payload, envelope.OccurredAt, envelope.CorrelationId, cancellationToken);
        }
        catch
        {
            // Liberta o claim para o retry do broker reprocessar.
            if (eventId != Guid.Empty)
                await inbox.ReleaseAsync(eventId, ConsumerName, cancellationToken);
            throw;
        }
    }

    private async Task IngestAsync(
        string platformCode, string externalContentId,
        SocialContentPayload payload, DateTime envelopeOccurredAt,
        string? correlationId, CancellationToken cancellationToken)
    {
        var platform = await store.FindPlatformByCodeAsync(platformCode, cancellationToken);
        if (platform == null)
        {
            logger.LogWarning(
                "SocialContentCollected: plataforma '{Platform}' desconhecida — evento ignorado",
                platformCode);
            return;
        }

        var contentHash = string.IsNullOrWhiteSpace(payload.ContentHash)
            ? null : payload.ContentHash.Trim();
        var existing = await store.FindPublicationAsync(
            platform.Id, externalContentId, contentHash, cancellationToken);

        SocialPublication publication;
        if (existing != null)
        {
            // Replay "pelo menos uma vez": não duplica, mas re-enfileira
            // a task — fecha a janela crash-entre-save-e-send (auto-cura;
            // o consumer de validação deduplica por HasValidationAsync).
            publication = existing;
            logger.LogDebug(
                "SocialContentCollected: duplicado ({Platform}/{ExternalId}) — task re-enfileirada",
                platformCode, externalContentId);
        }
        else
        {
            publication = new SocialPublication(
                platformId: platform.Id,
                externalContentId: externalContentId,
                contentType: string.IsNullOrWhiteSpace(payload.ContentType)
                    ? "unknown" : payload.ContentType.Trim().ToLowerInvariant(),
                collectedAt: payload.CollectedAt ?? envelopeOccurredAt,
                textContent: payload.TextContent,
                description: payload.Description,
                publishedAt: payload.PublishedAt,
                externalAuthorId: payload.ExternalAuthorId,
                originalUrl: payload.OriginalUrl,
                likes: payload.Engagement?.Likes,
                shares: payload.Engagement?.Shares,
                views: payload.Engagement?.Views,
                comments: payload.Engagement?.Comments,
                language: payload.Language,
                sourceReference: payload.SourceReference,
                rawPayloadReference: payload.RawPayloadReference,
                contentHash: contentHash);

            store.AddPublication(publication);
            await store.SaveAsync(cancellationToken);

            logger.LogInformation(
                "SocialContentCollected: {Platform}/{ExternalId} persistido (id={Id})",
                platformCode, externalContentId, publication.Id);
        }

        // Fan-out §1: ingestão bruta → task queues de validação e
        // resolução territorial. Corre também em replay dedup —
        // auto-cura da janela crash-entre-save-e-send.
        await tasks.EnqueuePublicationValidationAsync(
            publication.Id, correlationId, cancellationToken);
        await tasks.EnqueueTerritoryResolutionAsync(
            publication.Id, correlationId, cancellationToken);
    }
}
