namespace AEI.Application.Common.Interfaces;

/// <summary>
/// Gateway de IA — cadeia de providers dirigida pela tabela AiProviders
/// (ordem Priority, enable, budget mensal) com fallback para a cadeia por
/// defeito. CompleteAsync devolve (texto, provider) para auditoria;
/// EmbedAsync devolve EmbedResult (vetor + modelo).
/// </summary>
public interface IAiGateway
{
    Task<(string? Text, string Provider)> CompleteAsync(
        string prompt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Embedding do texto. Devolve (null, "") quando nenhum provider
    /// de embedding responde — o Model é a proveniência para
    /// TextEmbedding.Model (reprodutibilidade).
    /// </summary>
    Task<EmbedResult> EmbedAsync(
        string text, CancellationToken cancellationToken = default);
}

/// <summary>Vetor de embedding + modelo que o produziu ("" se indisponível).</summary>
public sealed record EmbedResult(float[]? Vector, string Model);
