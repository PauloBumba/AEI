using AEI.Domain.Knowledge;

namespace AEI.Application.Knowledge.Ports;

public interface IDocumentRepository
{
    Task<IReadOnlyList<Document>> GetDocumentsAsync(
        string? documentType = null,
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default);

    Task<Document?> GetDocumentAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Versão tracked nova — commit via pipeline.</summary>
    void Add(Document document);
    void AddVersion(DocumentVersion version);

    /// <summary>Versão existe? (validação de FK em comandos).</summary>
    Task<DocumentVersion?> FindVersionAsync(
        int id, CancellationToken cancellationToken = default);
}

public interface IDataSourceRepository
{
    Task<IReadOnlyList<DataSource>> GetSourcesAsync(
        bool? active = null,
        CancellationToken cancellationToken = default);

    /// <summary>Fonte tracked para update — null se não existir.</summary>
    Task<DataSource?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default);

    /// <summary>Já existe fonte com este nome (case-insensitive)?</summary>
    Task<bool> ExistsByNameAsync(
        string name, CancellationToken cancellationToken = default);

    void Add(DataSource source);
}

public interface ISourceClaimRepository
{
    Task<IReadOnlyList<SourceClaim>> GetClaimsAsync(
        string? entityType = null,
        string? entityReference = null,
        string? verificationStatus = null,
        int take = 50,
        CancellationToken cancellationToken = default);

    /// <summary>Claim existe? — validação de FK nos writes de Timeline.</summary>
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}

public interface IExtractionRepository
{
    Task<IReadOnlyList<Extraction>> GetExtractionsAsync(
        int? documentVersionId = null,
        string? extractionType = null,
        int take = 50,
        CancellationToken cancellationToken = default);

    void Add(Extraction extraction);
}

public interface IValidationRecordRepository
{
    Task<IReadOnlyList<ValidationRecord>> GetValidationsAsync(
        string? entityType = null,
        string? status = null,
        int take = 50,
        CancellationToken cancellationToken = default);

    /// <summary>Registo tracked para revisão — null se não existir.</summary>
    Task<ValidationRecord?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default);
}

public interface IDocumentSourceRepository
{
    Task<IReadOnlyList<DocumentSource>> GetDocumentSourcesAsync(
        int? documentId = null,
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default);
}

public interface ISourceAccessPolicyRepository
{
    Task<IReadOnlyList<SourceAccessPolicy>> GetPoliciesAsync(
        int? sourceId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Política tracked da fonte — null se nunca foi definida.</summary>
    Task<SourceAccessPolicy?> FindBySourceAsync(
        int sourceId, CancellationToken cancellationToken = default);

    void Add(SourceAccessPolicy policy);
}

public interface ISourceCollectionRepository
{
    Task<IReadOnlyList<SourceCollection>> GetCollectionsAsync(
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default);

    void Add(SourceCollection collection);
}

public interface ISourceUpdateHistoryRepository
{
    Task<IReadOnlyList<SourceUpdateHistory>> GetHistoryAsync(
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default);

    void Add(SourceUpdateHistory entry);
}
