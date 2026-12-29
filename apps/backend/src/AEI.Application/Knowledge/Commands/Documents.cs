using AEI.Application.Common;
using AEI.Application.Knowledge.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Knowledge;
using MediatR;

namespace AEI.Application.Knowledge.Commands;

/// <summary>
/// Regista um documento na base de conhecimento + a sua primeira
/// versão (v1). SourceId opcional — validado quando presente.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterDocumentCommand(
    string Title,
    string? DocumentType = null,
    string? Description = null,
    int? SourceId = null,
    string? StorageReference = null,
    string? ContentHash = null)
    : BaseCommand<Document>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "Document";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

/// <summary>
/// Acrescenta uma nova versão imutável a um documento existente
/// (version = max+1). ContentHash igual ao da versão mais recente →
/// 409 (conteúdo idêntico não é versão nova). Autorizado: Admin|Operator.
/// </summary>
public sealed record AddDocumentVersionCommand(
    int DocumentId,
    string? StorageReference = null,
    string? ContentHash = null)
    : BaseCommand<DocumentVersion>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "DocumentVersion";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

public sealed class RegisterDocumentCommandHandler(
    IDocumentRepository documents,
    IDataSourceRepository sources)
    : IRequestHandler<RegisterDocumentCommand, Document>
{
    public async Task<Document> Handle(
        RegisterDocumentCommand request, CancellationToken cancellationToken)
    {
        var title = request.Title?.Trim() ?? "";
        if (title.Length == 0)
            throw new ArgumentException("Title é obrigatório.");

        if (request.SourceId is not null)
        {
            var source = (await sources.GetSourcesAsync(null, cancellationToken))
                .FirstOrDefault(s => s.Id == request.SourceId);
            if (source == null)
                throw new KeyNotFoundException(
                    $"Fonte {request.SourceId} não encontrada.");
        }

        var document = new Document(
            title, DateTime.UtcNow, request.DocumentType?.Trim().ToLowerInvariant(),
            request.Description?.Trim(), request.SourceId);
        documents.Add(document);
        // v1 na mesma unidade de trabalho — documento nunca fica sem versão.
        // Via colecção Versions: document.Id só existe após o commit e o
        // fixup de relacionamento do EF propaga a FK real no SaveChanges.
        document.Versions.Add(new DocumentVersion(
            document.Id, 1, DateTime.UtcNow,
            request.StorageReference?.Trim(), request.ContentHash?.Trim()));
        return document;
    }
}

public sealed class AddDocumentVersionCommandHandler(
    IDocumentRepository documents)
    : IRequestHandler<AddDocumentVersionCommand, DocumentVersion>
{
    public async Task<DocumentVersion> Handle(
        AddDocumentVersionCommand request, CancellationToken cancellationToken)
    {
        var document = await documents.GetDocumentAsync(request.DocumentId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Documento {request.DocumentId} não encontrado.");

        var latest = document.Versions.OrderByDescending(v => v.Version).FirstOrDefault();
        var hash = request.ContentHash?.Trim();
        if (hash is { Length: > 0 } && latest?.ContentHash == hash)
            throw new InvalidOperationException(
                "O ContentHash é idêntico ao da versão mais recente — não é uma versão nova.");

        var version = new DocumentVersion(
            document.Id, (latest?.Version ?? 0) + 1, DateTime.UtcNow,
            request.StorageReference?.Trim(), hash);
        documents.AddVersion(version);
        return version;
    }
}
