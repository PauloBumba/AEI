using AEI.Application.Knowledge.Ports;
using AEI.Domain.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class DocumentRepository(DbContext dbContext) : IDocumentRepository
{
    public async Task<IReadOnlyList<Document>> GetDocumentsAsync(
        string? documentType = null,
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Document>()
            .AsNoTracking()
            .Include(d => d.Source)
            .Include(d => d.Versions)
            .AsQueryable();

        if (documentType is not null)
            query = query.Where(d => d.DocumentType == documentType);
        if (sourceId is not null)
            query = query.Where(d => d.SourceId == sourceId);

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<Document?> GetDocumentAsync(int id, CancellationToken cancellationToken = default)
        => await dbContext.Set<Document>()
            .AsNoTracking()
            .Include(d => d.Source)
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public void Add(Document document) => dbContext.Set<Document>().Add(document);
    public void AddVersion(DocumentVersion version) => dbContext.Set<DocumentVersion>().Add(version);

    public Task<DocumentVersion?> FindVersionAsync(
        int id, CancellationToken cancellationToken = default)
        => dbContext.Set<DocumentVersion>().AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
}

public class DataSourceRepository(DbContext dbContext) : IDataSourceRepository
{
    public async Task<IReadOnlyList<DataSource>> GetSourcesAsync(
        bool? active = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<DataSource>().AsNoTracking().AsQueryable();
        if (active is not null)
            query = query.Where(s => s.Active == active);

        return await query
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<DataSource?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default)
        => dbContext.Set<DataSource>()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(
        string name, CancellationToken cancellationToken = default)
        => dbContext.Set<DataSource>().AsNoTracking().AnyAsync(
            s => s.Name.ToLower() == name.ToLower(), cancellationToken);

    public void Add(DataSource source) => dbContext.Set<DataSource>().Add(source);
}

public class SourceClaimRepository(DbContext dbContext) : ISourceClaimRepository
{
    public async Task<IReadOnlyList<SourceClaim>> GetClaimsAsync(
        string? entityType = null,
        string? entityReference = null,
        string? verificationStatus = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<SourceClaim>()
            .AsNoTracking()
            .Include(c => c.Source)
            .AsQueryable();

        if (entityType is not null)
            query = query.Where(c => c.EntityType == entityType);
        if (entityReference is not null)
            query = query.Where(c => c.EntityReference == entityReference);
        if (verificationStatus is not null)
            query = query.Where(c => c.VerificationStatus == verificationStatus);

        return await query
            .OrderByDescending(c => c.CollectedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.Set<SourceClaim>().AnyAsync(c => c.Id == id, cancellationToken);
}

public class ExtractionRepository(DbContext dbContext) : IExtractionRepository
{
    public async Task<IReadOnlyList<Extraction>> GetExtractionsAsync(
        int? documentVersionId = null,
        string? extractionType = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Extraction>()
            .AsNoTracking()
            .Include(e => e.Version)
            .AsQueryable();

        if (documentVersionId is not null)
            query = query.Where(e => e.DocumentVersionId == documentVersionId);
        if (extractionType is not null)
            query = query.Where(e => e.ExtractionType == extractionType);

        return await query
            .OrderByDescending(e => e.ExtractedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(Extraction extraction)
        => dbContext.Set<Extraction>().Add(extraction);
}

public class ValidationRecordRepository(DbContext dbContext) : IValidationRecordRepository
{
    public async Task<IReadOnlyList<ValidationRecord>> GetValidationsAsync(
        string? entityType = null,
        string? status = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<ValidationRecord>().AsNoTracking().AsQueryable();

        if (entityType is not null)
            query = query.Where(v => v.EntityType == entityType);
        if (status is not null)
            query = query.Where(v => v.Status == status);

        return await query
            .OrderByDescending(v => v.ReviewedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<ValidationRecord?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default)
        => dbContext.Set<ValidationRecord>()
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
}

public class DocumentSourceRepository(DbContext dbContext) : IDocumentSourceRepository
{
    public async Task<IReadOnlyList<DocumentSource>> GetDocumentSourcesAsync(
        int? documentId = null,
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<DocumentSource>()
            .AsNoTracking()
            .Include(l => l.Document)
            .Include(l => l.Source)
            .AsQueryable();

        if (documentId is not null)
            query = query.Where(l => l.DocumentId == documentId);
        if (sourceId is not null)
            query = query.Where(l => l.SourceId == sourceId);

        return await query
            .OrderBy(l => l.DocumentId)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}

public class SourceAccessPolicyRepository(DbContext dbContext) : ISourceAccessPolicyRepository
{
    public async Task<IReadOnlyList<SourceAccessPolicy>> GetPoliciesAsync(
        int? sourceId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<SourceAccessPolicy>()
            .AsNoTracking()
            .Include(p => p.Source)
            .AsQueryable();

        if (sourceId is not null)
            query = query.Where(p => p.SourceId == sourceId);

        return await query
            .OrderBy(p => p.Source!.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<SourceAccessPolicy?> FindBySourceAsync(
        int sourceId, CancellationToken cancellationToken = default)
        => dbContext.Set<SourceAccessPolicy>()
            .FirstOrDefaultAsync(p => p.SourceId == sourceId, cancellationToken);

    public void Add(SourceAccessPolicy policy)
        => dbContext.Set<SourceAccessPolicy>().Add(policy);
}

public class SourceCollectionRepository(DbContext dbContext) : ISourceCollectionRepository
{
    public async Task<IReadOnlyList<SourceCollection>> GetCollectionsAsync(
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<SourceCollection>()
            .AsNoTracking()
            .Include(r => r.Source)
            .AsQueryable();

        if (sourceId is not null)
            query = query.Where(r => r.SourceId == sourceId);

        return await query
            .OrderByDescending(r => r.StartedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(SourceCollection collection)
        => dbContext.Set<SourceCollection>().Add(collection);
}

public class SourceUpdateHistoryRepository(DbContext dbContext) : ISourceUpdateHistoryRepository
{
    public async Task<IReadOnlyList<SourceUpdateHistory>> GetHistoryAsync(
        int? sourceId = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<SourceUpdateHistory>()
            .AsNoTracking()
            .Include(h => h.Source)
            .AsQueryable();

        if (sourceId is not null)
            query = query.Where(h => h.SourceId == sourceId);

        return await query
            .OrderByDescending(h => h.At)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(SourceUpdateHistory entry)
        => dbContext.Set<SourceUpdateHistory>().Add(entry);
}
