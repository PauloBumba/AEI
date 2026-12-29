using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Workers `aei.nlp.entities|sentiment|topics` — análise de conteúdo
/// via IA (EVENT_DRIVEN_ARCHITECTURE §3, "Worker IA"). O mesmo
/// consumer está registado nas três filas; o AnalysisType da task
/// determina o comportamento.
///
/// - Publicação inexistente / sem texto → skip honesto;
/// - Já existe ContentAnalysis do tipo → skip (dedup; reprocessamento
///   com novo model_version é decisão editorial futura);
/// - Resposta vazia ou JSON inválido do LLM → skip com warning
///   (qualidade de dados, não falha de infra — não vai para DLQ);
/// - entities → ContentAnalysis("entities") + PublicationEntityLink
///   por entidade válida (method="llm", confidence da IA);
/// - sentiment → ContentAnalysis("sentiment") com score/label;
/// - topics → ContentAnalysis("topics").
/// - ModelVersion = provider que respondeu (auditoria AiProviders);
/// - Idempotência Inbox por TaskId; falha liberta o claim.
/// </summary>
public sealed class NlpAnalysisConsumer(
    INlpAnalysisStore store,
    IAiGateway ai,
    IInboxStore inbox,
    ILogger<NlpAnalysisConsumer> logger)
    : IConsumer<NlpAnalyzeTask>
{
    public const string ConsumerName = "nlp-analysis";

    private static readonly HashSet<string> EntityTypes = new(StringComparer.Ordinal)
        { "person", "party", "coalition", "candidate", "topic" };
    private static readonly HashSet<string> AnalysisTypes = new(StringComparer.Ordinal)
        { NlpAnalyzeTask.Entities, NlpAnalyzeTask.Sentiment, NlpAnalyzeTask.Topics };

    public async Task Consume(ConsumeContext<NlpAnalyzeTask> context)
    {
        var task = context.Message;
        if (task.PublicationId <= 0 || !AnalysisTypes.Contains(task.AnalysisType))
            throw new ArgumentException(
                $"NlpAnalyzeTask inválida: PublicationId={task.PublicationId}, AnalysisType='{task.AnalysisType}'");

        if (!await inbox.TryMarkProcessedAsync(
                task.TaskId, ConsumerName, context.CancellationToken))
        {
            logger.LogDebug("NlpAnalysis: task {TaskId} já processada", task.TaskId);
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
        NlpAnalyzeTask task, CancellationToken cancellationToken = default)
    {
        var publication = await store.GetPublicationAsync(
            task.PublicationId, cancellationToken);
        if (publication == null)
        {
            logger.LogWarning(
                "NlpAnalysis: publicação {PublicationId} não existe — ignorado",
                task.PublicationId);
            return;
        }

        var text = publication.TextContent ?? publication.Description;
        if (string.IsNullOrWhiteSpace(text))
        {
            logger.LogDebug(
                "NlpAnalysis: publicação {PublicationId} sem texto — nada a analisar",
                publication.Id);
            return;
        }

        if (await store.HasAnalysisAsync(publication.Id, task.AnalysisType, cancellationToken))
        {
            logger.LogDebug(
                "NlpAnalysis: publicação {PublicationId} já tem análise '{Type}'",
                publication.Id, task.AnalysisType);
            return;
        }

        var (response, provider) = await ai.CompleteAsync(
            BuildPrompt(task.AnalysisType, text), cancellationToken);
        if (string.IsNullOrWhiteSpace(response))
        {
            logger.LogWarning(
                "NlpAnalysis: IA sem resposta para publicação {PublicationId} ({Type})",
                publication.Id, task.AnalysisType);
            return;
        }

        var json = ExtractJson(response);
        if (json == null)
        {
            logger.LogWarning(
                "NlpAnalysis: resposta da IA não é JSON para publicação {PublicationId} ({Type})",
                publication.Id, task.AnalysisType);
            return;
        }

        var root = json.Value;
        switch (task.AnalysisType)
        {
            case NlpAnalyzeTask.Entities:
                await WriteEntitiesAsync(publication, root, provider, cancellationToken);
                break;
            case NlpAnalyzeTask.Sentiment:
                WriteSentiment(publication, root, provider);
                break;
            case NlpAnalyzeTask.Topics:
                WriteTopics(publication, root, provider);
                break;
        }

        await store.SaveAsync(cancellationToken);
        logger.LogInformation(
            "NlpAnalysis: publicação {PublicationId} → {Type} ({Provider})",
            publication.Id, task.AnalysisType, provider);
    }

    private async Task WriteEntitiesAsync(
        SocialPublication publication, JsonElement json, string provider,
        CancellationToken cancellationToken)
    {
        var links = 0;
        foreach (var item in EnumerateArray(json))
        {
            var type = GetString(item, "entity_type", "entityType")?.Trim().ToLowerInvariant();
            var reference = GetString(item, "entity_reference", "entityReference")?.Trim();
            var confidence = GetDouble(item, "confidence");
            if (type == null || reference == null || !EntityTypes.Contains(type))
                continue;
            if (await store.HasEntityLinkAsync(
                    publication.Id, type, reference, cancellationToken))
                continue;

            store.AddEntityLink(new PublicationEntityLink(
                publication.Id, type, reference, confidence, "llm"));
            links++;
        }

        store.AddAnalysis(new ContentAnalysis(
            publication.Id, NlpAnalyzeTask.Entities, DateTime.UtcNow,
            resultJson: links > 0 ? json.GetRawText() : "[]",
            confidence: links > 0 ? 1.0 : null,
            modelVersion: provider));
    }

    private void WriteSentiment(
        SocialPublication publication, JsonElement json, string provider)
    {
        var score = GetDouble(json, "score");
        var label = GetString(json, "label")?.Trim().ToLowerInvariant();
        var confidence = GetDouble(json, "confidence");
        var result = JsonSerializer.Serialize(new
        {
            score, label,
            valid = score is >= -1.0 and <= 1.0
                && label is "positive" or "negative" or "neutral" or "mixed",
        });

        store.AddAnalysis(new ContentAnalysis(
            publication.Id, NlpAnalyzeTask.Sentiment, DateTime.UtcNow,
            resultJson: result, confidence: confidence,
            modelVersion: provider));
    }

    private void WriteTopics(
        SocialPublication publication, JsonElement json, string provider)
    {
        var count = 0;
        foreach (var item in EnumerateArray(json))
        {
            // Aceita {"topic": "..."} ou string simples.
            var topic = item.ValueKind == JsonValueKind.String
                ? item.GetString()
                : GetString(item, "topic", "theme");
            if (!string.IsNullOrWhiteSpace(topic)) count++;
        }

        store.AddAnalysis(new ContentAnalysis(
            publication.Id, NlpAnalyzeTask.Topics, DateTime.UtcNow,
            resultJson: json.GetRawText(), confidence: count > 0 ? 1.0 : null,
            modelVersion: provider));
    }

    private static string BuildPrompt(string analysisType, string text) => analysisType switch
    {
        NlpAnalyzeTask.Entities =>
            "Extraia as entidades mencionadas no texto (pessoas, partidos, coligações, candidaturas, temas). " +
            "Responda APENAS com JSON: [{\"entity_type\":\"person|party|coalition|candidate|topic\",\"entity_reference\":\"nome\",\"confidence\":0.0-1.0}]. " +
            $"Texto: {text}",
        NlpAnalyzeTask.Sentiment =>
            "Analise o sentimento do texto face ao processo eleitoral angolano. " +
            "Responda APENAS com JSON: {\"score\":-1.0..1.0,\"label\":\"positive|negative|neutral|mixed\",\"confidence\":0.0-1.0}. " +
            $"Texto: {text}",
        _ =>
            "Classifique os temas do texto. " +
            "Responda APENAS com JSON: [{\"topic\":\"tema-curto\",\"confidence\":0.0-1.0}]. " +
            $"Texto: {text}",
    };

    /// <summary>Extrai o primeiro objecto/array JSON da resposta (tolera fences markdown e texto extra).</summary>
    private static JsonElement? ExtractJson(string response)
    {
        var start = response.IndexOfAny(['{', '[']);
        var end = response.LastIndexOfAny(['}', ']']);
        if (start < 0 || end <= start) return null;
        try
        {
            using var doc = JsonDocument.Parse(response[start..(end + 1)]);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<JsonElement> EnumerateArray(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Array) yield break;
        foreach (var item in json.EnumerateArray()) yield return item;
    }

    private static string? GetString(JsonElement el, params string[] names)
    {
        if (el.ValueKind != JsonValueKind.Object) return null;
        foreach (var name in names)
            if (el.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
                return prop.GetString();
        return null;
    }

    private static double? GetDouble(JsonElement el, params string[] names)
    {
        if (el.ValueKind != JsonValueKind.Object) return null;
        foreach (var name in names)
        {
            if (!el.TryGetProperty(name, out var prop)) continue;
            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDouble(out var d))
                return d;
        }
        return null;
    }
}
