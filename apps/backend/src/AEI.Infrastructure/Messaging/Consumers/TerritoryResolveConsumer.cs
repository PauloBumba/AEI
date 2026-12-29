using AEI.Application.Common.Interfaces;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Worker `aei.territory.resolve` — resolve o `ProvinceGuess` da
/// publicação contra o catálogo `GeographicUnit` (nível province) e
/// regista `MentionTerritoryLink` SÓ com evidência
/// (EVENT_DRIVEN_ARCHITECTURE §3; DOMAIN_MODEL.md §8/§9).
///
/// - Publicação inexistente → skip honesto;
/// - Sem ProvinceGuess → skip (nada a resolver — nunca inferir);
/// - Guess sem correspondência no catálogo → skip (desconhecido);
/// - Match → link com ProvinceCode do catálogo + Confidence da
///   publicação + Evidence = o próprio guess validado;
/// - Já existe link para publicação+província → skip (replay).
/// - Idempotência Inbox por TaskId; falha liberta o claim para retry.
/// </summary>
public sealed class TerritoryResolveConsumer(
    ITerritoryResolutionStore store,
    IInboxStore inbox,
    ILogger<TerritoryResolveConsumer> logger)
    : IConsumer<TerritoryResolveTask>
{
    public const string ConsumerName = "territory-resolve";

    public async Task Consume(ConsumeContext<TerritoryResolveTask> context)
    {
        var task = context.Message;
        if (task.PublicationId <= 0)
            throw new ArgumentException(
                $"TerritoryResolveTask com PublicationId inválido: {task.PublicationId}");

        if (!await inbox.TryMarkProcessedAsync(
                task.TaskId, ConsumerName, context.CancellationToken))
        {
            logger.LogDebug(
                "TerritoryResolve: task {TaskId} já processada", task.TaskId);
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
        TerritoryResolveTask task, CancellationToken cancellationToken = default)
    {
        var publication = await store.GetPublicationAsync(
            task.PublicationId, cancellationToken);
        if (publication == null)
        {
            logger.LogWarning(
                "TerritoryResolve: publicação {PublicationId} não existe — ignorado",
                task.PublicationId);
            return;
        }

        if (string.IsNullOrWhiteSpace(publication.ProvinceGuess))
        {
            logger.LogDebug(
                "TerritoryResolve: publicação {PublicationId} sem ProvinceGuess — nada a resolver",
                publication.Id);
            return;
        }

        var guess = publication.ProvinceGuess.Trim();
        var unit = await store.FindProvinceAsync(guess, cancellationToken);
        if (unit == null)
        {
            logger.LogInformation(
                "TerritoryResolve: guess '{Guess}' da publicação {PublicationId} sem correspondência provincial — link não criado",
                guess, publication.Id);
            return;
        }

        if (await store.HasLinkAsync(publication.Id, unit.Code, cancellationToken))
        {
            logger.LogDebug(
                "TerritoryResolve: publicação {PublicationId} já ligada a {ProvinceCode}",
                publication.Id, unit.Code);
            return;
        }

        store.AddLink(new MentionTerritoryLink(
            provinceCode: unit.Code,
            evidence: $"province_guess='{guess}' validado contra o catálogo geográfico",
            publicationId: publication.Id,
            confidence: publication.TerritoryConfidence));
        await store.SaveAsync(cancellationToken);

        logger.LogInformation(
            "TerritoryResolve: publicação {PublicationId} → {ProvinceCode} (confiança {Confidence})",
            publication.Id, unit.Code, publication.TerritoryConfidence);
    }
}
