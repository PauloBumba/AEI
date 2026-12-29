using AEI.Application.Common;
using AEI.Application.Common.Interfaces;
using AEI.Application.Electoral.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Electoral;
using AEI.Domain.Events;
using MediatR;

namespace AEI.Application.Electoral.Commands;

/// <summary>Linha de resultado a ingerir (uma célula da grelha oficial).</summary>
public sealed record ResultIngestRow(
    int? ProvinceId,
    int? CandidacyId,
    int? Round,
    string? VoteCategory,
    long? Votes,
    decimal? Percentage);

/// <summary>
/// Publica uma nova versão de resultados oficiais — NUNCA update
/// destrutivo: cada linha cria um ElectoralResult novo que aponta a
/// versão corrente anterior via SupersedesId (DOMAIN_MODEL.md §3).
/// Resposta: número de linhas publicadas. Autorizado: Admin|Operator.
/// </summary>
public sealed record PublishElectoralResultsCommand(
    int ElectionId,
    string Version,
    IReadOnlyList<ResultIngestRow> Rows,
    string? SourceReference = null,
    DateTime? PublishedAt = null)
    : BaseCommand<int>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "ElectoralResult";

    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["official-results"];
}

public sealed class PublishElectoralResultsCommandHandler(
    IElectoralResultRepository results,
    IElectionRepository elections,
    IDomainEventService domainEventService)
    : IRequestHandler<PublishElectoralResultsCommand, int>
{
    private static readonly HashSet<string> AllowedVersions =
        new(StringComparer.OrdinalIgnoreCase) { "provisorio", "definitivo", "retificado" };

    public async Task<int> Handle(
        PublishElectoralResultsCommand request, CancellationToken cancellationToken)
    {
        var version = request.Version?.Trim().ToLowerInvariant() ?? "";
        if (!AllowedVersions.Contains(version))
            throw new ArgumentException(
                $"Versão inválida '{request.Version}'. Valores: provisorio|definitivo|retificado.");

        if (request.Rows.Count == 0)
            throw new ArgumentException("O lote de resultados não pode estar vazio.");

        var election = (await elections.GetAllAsync(cancellationToken))
            .FirstOrDefault(e => e.Id == request.ElectionId)
            ?? throw new KeyNotFoundException($"Eleição {request.ElectionId} não encontrada.");

        // Versões correntes da eleição — chave do supersedes por linha.
        var current = (await results.GetCurrentResultsAsync(request.ElectionId, cancellationToken))
            .GroupBy(r => (r.ProvinceId, r.CandidacyId, r.Round, r.VoteCategory))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Id).First());

        var publishedAt = request.PublishedAt ?? DateTime.UtcNow;
        var published = 0;
        var batchKeys = new HashSet<(int?, int?, int?, string?)>();

        foreach (var row in request.Rows)
        {
            var key = (row.ProvinceId, row.CandidacyId, row.Round,
                string.IsNullOrWhiteSpace(row.VoteCategory) ? null : row.VoteCategory.Trim().ToLowerInvariant());

            // Duas células com a mesma chave no mesmo lote criariam duas
            // "versões correntes" — inválido.
            if (!batchKeys.Add(key))
                throw new ArgumentException(
                    "O lote contém células duplicadas (mesma província/candidatura/ronda/categoria).");

            current.TryGetValue(key, out var previous);

            var result = new ElectoralResult(
                request.ElectionId, row.CandidacyId, row.ProvinceId, row.Round,
                row.Votes, row.Percentage, request.SourceReference, publishedAt,
                version, key.Item4, previous?.Id);

            results.Add(result);
            published++;
        }

        // Evento no outbox na mesma transação (TransactionBehavior faz o
        // commit dos resultados + outbox_message atomicamente).
        await domainEventService.PublishAsync(
            new ResultPublishedDomainEvent(request.ElectionId, version, published),
            cancellationToken);

        return published;
    }
}
