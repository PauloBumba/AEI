using System.Text.Json;
using AEI.Application.Common;
using AEI.Application.Knowledge.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Knowledge;
using MediatR;

namespace AEI.Application.Knowledge.Commands;

/// <summary>
/// Regista o resultado de uma extracção sobre uma versão de documento
/// (texto, entidades, tabelas...). ResultJson tem de ser JSON válido
/// quando fornecido; ModelVersion regista o modelo produtor
/// (reprodutibilidade). Autorizado: Admin|Operator.
/// </summary>
public sealed record RecordExtractionCommand(
    int DocumentVersionId, string ExtractionType,
    string? ResultJson = null, string? ModelVersion = null)
    : BaseCommand<Extraction>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "Extraction";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

public sealed class RecordExtractionCommandHandler(
    IExtractionRepository extractions,
    IDocumentRepository documents)
    : IRequestHandler<RecordExtractionCommand, Extraction>
{
    public async Task<Extraction> Handle(
        RecordExtractionCommand request, CancellationToken cancellationToken)
    {
        var type = request.ExtractionType?.Trim().ToLowerInvariant() ?? "";
        if (type.Length == 0)
            throw new ArgumentException("ExtractionType é obrigatório.");

        if (!string.IsNullOrWhiteSpace(request.ResultJson))
        {
            try
            {
                JsonDocument.Parse(request.ResultJson);
            }
            catch (JsonException ex)
            {
                throw new ArgumentException(
                    $"ResultJson não é JSON válido: {ex.Message}");
            }
        }

        var version = await documents.FindVersionAsync(
            request.DocumentVersionId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"DocumentVersion {request.DocumentVersionId} não encontrada.");

        var extraction = new Extraction(version.Id, type, DateTime.UtcNow,
            request.ResultJson, request.ModelVersion?.Trim());
        extractions.Add(extraction);
        return extraction;
    }
}
