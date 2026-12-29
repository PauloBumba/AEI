using AEI.Application.Common;
using AEI.Application.Knowledge.Ports;
using AEI.Application.Knowledge.Queries;
using AEI.Domain.Knowledge;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Knowledge;

/// <summary>
/// Bounded context Knowledge — queries CQRS de documentos, fontes e
/// claims contra PostgreSQL real. Semeia o schema legado (PascalCase)
/// e valida DTOs, ordenação, filtros, versões de documento e o vazio
/// honesto.
/// </summary>
public sealed class KnowledgeIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(_postgres.GetConnectionString()));
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<AeiDbContext>());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AeiRoles).Assembly,
            typeof(AEI.Infrastructure.Services.DependencyInjection).Assembly));
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDataSourceRepository, DataSourceRepository>();
        services.AddScoped<ISourceClaimRepository, SourceClaimRepository>();
        services.AddScoped<IExtractionRepository, ExtractionRepository>();
        services.AddScoped<IValidationRecordRepository, ValidationRecordRepository>();
        services.AddScoped<IDocumentSourceRepository, DocumentSourceRepository>();
        services.AddScoped<ISourceAccessPolicyRepository, SourceAccessPolicyRepository>();
        services.AddScoped<ISourceCollectionRepository, SourceCollectionRepository>();
        services.AddScoped<ISourceUpdateHistoryRepository, SourceUpdateHistoryRepository>();

        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private static async Task SeedAsync(AeiDbContext db)
    {
        var cne = new DataSource("CNE", "official",
            "https://www.cne.ao", "Fonte oficial de resultados");
        var media = new DataSource("Jornal Angolano", "news",
            "https://www.jornalangolano.ao", active: false);
        db.DataSources.AddRange(cne, media);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var lei = new Document("Lei Orgânica do Processo Eleitoral", now.AddDays(-30),
            documentType: "lei", description: "Diploma legal do processo eleitoral",
            sourceId: cne.Id);
        var programa = new Document("Programa do MPLA 2027", now.AddDays(-10),
            documentType: "programa", description: "Programa eleitoral",
            sourceId: null);
        var learned = new Document("Resumo auto-aprendido", now.AddDays(-80),
            documentType: "qa-learned", description: "Documento gerado por Q&A");
        db.Documents.AddRange(lei, programa, learned);
        await db.SaveChangesAsync();

        db.DocumentVersions.AddRange(
            new DocumentVersion(lei.Id, 1, now.AddDays(-30),
                storageReference: "minio://docs/loe-v1.pdf", contentHash: "abc123"),
            new DocumentVersion(lei.Id, 2, now.AddDays(-5),
                storageReference: "minio://docs/loe-v2.pdf", contentHash: "def456"));
        await db.SaveChangesAsync();
        var leiV2 = await db.DocumentVersions
            .Where(v => v.DocumentId == lei.Id && v.Version == 2)
            .SingleAsync();

        db.DocumentSources.AddRange(
            new DocumentSource(lei.Id, cne.Id),
            new DocumentSource(programa.Id, cne.Id));

        db.SourceAccessPolicies.AddRange(
            new SourceAccessPolicy(cne.Id, "public",
                reviewedAt: now.AddDays(-10), termsNote: "Site oficial aberto"),
            new SourceAccessPolicy(media.Id, "restricted",
                reviewedAt: now.AddDays(-20), termsNote: "Paywall parcial"));

        db.SourceCollections.AddRange(
            new SourceCollection(cne.Id, now.AddHours(-3),
                finishedAt: now.AddHours(-2), itemsCollected: 14, status: "ok"),
            new SourceCollection(media.Id, now.AddHours(-1),
                status: "error", error: "HTTP 403"));

        db.SourceUpdateHistories.AddRange(
            new SourceUpdateHistory(cne.Id, "added", now.AddDays(-40), "Registada no catálogo"),
            new SourceUpdateHistory(media.Id, "policy_change", now.AddDays(-15),
                "public → restricted"));

        db.Extractions.AddRange(
            new Extraction(leiV2.Id, "entities", now.AddDays(-4),
                resultJson: "{\"entities\":3}", modelVersion: "ner-v2"),
            new Extraction(leiV2.Id, "tables", now.AddDays(-4),
                modelVersion: "table-v1"));

        db.ValidationRecords.AddRange(
            new ValidationRecord("claim", 1, now.AddHours(-2),
                status: "pending", notes: "Aguardando revisão"),
            new ValidationRecord("extraction", 9, now.AddHours(-5),
                status: "approved", reviewer: "editor@aei.ao"));

        await db.SaveChangesAsync();

        db.SourceClaims.AddRange(
            new SourceClaim(cne.Id, "Angola realizou eleições autárquicas em 2025",
                now.AddDays(-2), entityType: "Election", entityReference: "2025",
                territoryCode: "AO", verificationStatus: "verified",
                sourceReference: "cne.ao/comunicado/2025"),
            new SourceClaim(media.Id, "A oposição contesta apuramento",
                now.AddDays(-1), entityType: "PoliticalParty",
                entityReference: "UNITA", verificationStatus: "unverified"),
            new SourceClaim(cne.Id, "Afirmação antiga sem entidade",
                now.AddDays(-60), verificationStatus: "disputed"));

        await db.SaveChangesAsync();
    }

    private ISender Sender => _services.GetRequiredService<ISender>();

    [Fact]
    public async Task Documents_OrderedByCreatedAtDesc_WithSourceAndVersionsCount()
    {
        var result = await Sender.Send(new GetDocumentsQuery());

        Assert.NotNull(result);
        Assert.Equal(3, result.Count);
        Assert.Equal("Programa do MPLA 2027", result[0].Title); // -10d, mais recente
        Assert.Null(result[0].SourceName); // sem fonte — honesto
        Assert.Equal("Lei Orgânica do Processo Eleitoral", result[1].Title);
        Assert.Equal("CNE", result[1].SourceName);
        Assert.Equal("official", result[1].SourceKind);
        Assert.Equal(2, result[1].VersionsCount);
        Assert.Equal("Resumo auto-aprendido", result[2].Title); // -80d, mais antigo
    }

    [Fact]
    public async Task Documents_FilterByType_AndBySource()
    {
        var byType = await Sender.Send(new GetDocumentsQuery(DocumentType: "lei"));
        Assert.Single(byType);
        Assert.Equal("Lei Orgânica do Processo Eleitoral", byType[0].Title);

        var bySource = await Sender.Send(
            new GetDocumentsQuery(SourceId: 1)); // CNE — learned não tem fonte
        var single = Assert.Single(bySource);
        Assert.Equal("Lei Orgânica do Processo Eleitoral", single.Title);
    }

    [Fact]
    public async Task Document_Detail_IncludesVersionsDesc()
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var leiId = await db.Documents
            .Where(d => d.Title.Contains("Lei Orgânica"))
            .Select(d => d.Id).SingleAsync();

        var detail = await Sender.Send(new GetDocumentQuery(leiId));

        Assert.NotNull(detail);
        Assert.Equal("CNE", detail.SourceName);
        Assert.Equal("official", detail.SourceKind);
        Assert.Equal(2, detail.Versions.Count);
        Assert.Equal(2, detail.Versions[0].Version); // v2 primeiro
        Assert.Equal("minio://docs/loe-v2.pdf", detail.Versions[0].StorageReference);
    }

    [Fact]
    public async Task Document_NotFound_ReturnsNull()
    {
        var detail = await Sender.Send(new GetDocumentQuery(9999));
        Assert.Null(detail);
    }

    [Fact]
    public async Task Sources_FilterByActive_OrderedByName()
    {
        var all = await Sender.Send(new GetDataSourcesQuery());
        Assert.Equal(2, all.Count);
        Assert.Equal("CNE", all[0].Name);
        Assert.Equal("Jornal Angolano", all[1].Name);

        var active = await Sender.Send(new GetDataSourcesQuery(Active: true));
        Assert.Single(active);
        Assert.Equal("CNE", active[0].Name);
        Assert.True(active[0].Active);
    }

    [Fact]
    public async Task Claims_OrderedByCollectedAtDesc_WithSourceResolved()
    {
        var claims = await Sender.Send(new GetSourceClaimsQuery());

        Assert.Equal(3, claims.Count);
        Assert.Equal("A oposição contesta apuramento", claims[0].Claim); // -1d mais recente
        Assert.Equal("Jornal Angolano", claims[0].SourceName);
        Assert.Equal("unverified", claims[0].VerificationStatus);
        Assert.Equal("CNE", claims[1].SourceName);
        Assert.Equal("verified", claims[1].VerificationStatus);
        Assert.Equal("AO", claims[1].TerritoryCode);
    }

    [Fact]
    public async Task Claims_Filters_ByEntityType_EntityReference_AndStatus()
    {
        var byEntity = await Sender.Send(
            new GetSourceClaimsQuery(EntityType: "Election", EntityReference: "2025"));
        Assert.Single(byEntity);
        Assert.Equal("verified", byEntity[0].VerificationStatus);

        var byStatus = await Sender.Send(
            new GetSourceClaimsQuery(VerificationStatus: "disputed"));
        Assert.Single(byStatus);
        Assert.Equal("Afirmação antiga sem entidade", byStatus[0].Claim);

        var empty = await Sender.Send(
            new GetSourceClaimsQuery(EntityType: "Person", EntityReference: "inexistente"));
        Assert.Empty(empty); // vazio honesto
    }

    [Fact]
    public async Task Extractions_FilterByVersion_AndType_WithDocumentResolved()
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var version = await db.DocumentVersions
            .Where(v => v.Version == 2)
            .Select(v => new { v.Id, v.DocumentId })
            .SingleAsync();

        var all = await Sender.Send(new GetExtractionsQuery(DocumentVersionId: version.Id));
        Assert.Equal(2, all.Count);
        Assert.All(all, e => Assert.Equal(version.Id, e.DocumentVersionId));
        Assert.All(all, e => Assert.Equal(version.DocumentId, e.DocumentId)); // via Version.Document

        var byType = await Sender.Send(new GetExtractionsQuery(
            DocumentVersionId: version.Id, ExtractionType: "entities"));
        var single = Assert.Single(byType);
        Assert.Equal("ner-v2", single.ModelVersion);
        Assert.Equal("entities", single.ExtractionType);

        var empty = await Sender.Send(new GetExtractionsQuery(ExtractionType: "ocr"));
        Assert.Empty(empty);
    }

    [Fact]
    public async Task DocumentSources_ResolveDocument_AndSource()
    {
        var links = await Sender.Send(new GetDocumentSourcesQuery());

        Assert.Equal(2, links.Count);
        Assert.All(links, l => Assert.Equal("CNE", l.SourceName));
        Assert.All(links, l => Assert.Equal("official", l.SourceKind));
        Assert.Contains(links, l => l.DocumentTitle.Contains("Lei Orgânica"));
        Assert.Contains(links, l => l.DocumentTitle.Contains("Programa"));

        var byDoc = await Sender.Send(new GetDocumentSourcesQuery(DocumentId: links[0].DocumentId));
        Assert.Single(byDoc);
    }

    [Fact]
    public async Task SourcePolicies_OrderedBySourceName_WithTerms()
    {
        var policies = await Sender.Send(new GetSourcePoliciesQuery());

        Assert.Equal(2, policies.Count);
        Assert.Equal("CNE", policies[0].SourceName);
        Assert.Equal("public", policies[0].Policy);
        Assert.Equal("Site oficial aberto", policies[0].TermsNote);
        Assert.Equal("restricted", policies[1].Policy);

        var onlyCne = await Sender.Send(
            new GetSourcePoliciesQuery(SourceId: policies[0].SourceId));
        Assert.Single(onlyCne);
    }

    [Fact]
    public async Task SourceCollections_OrderedByStartedAtDesc_WithSource()
    {
        var runs = await Sender.Send(new GetSourceCollectionsQuery());

        Assert.Equal(2, runs.Count);
        Assert.Equal("error", runs[0].Status); // -1h, mais recente
        Assert.Equal("HTTP 403", runs[0].Error);
        Assert.Equal("Jornal Angolano", runs[0].SourceName);
        Assert.Equal("ok", runs[1].Status);
        Assert.Equal(14, runs[1].ItemsCollected);

        var bySource = await Sender.Send(
            new GetSourceCollectionsQuery(SourceId: runs[1].SourceId));
        Assert.Single(bySource);
    }

    [Fact]
    public async Task SourceHistory_OrderedByAtDesc()
    {
        var history = await Sender.Send(new GetSourceHistoryQuery());

        Assert.Equal(2, history.Count);
        Assert.Equal("policy_change", history[0].ChangeType); // -15d
        Assert.Equal("public → restricted", history[0].Notes);
        Assert.Equal("Jornal Angolano", history[0].SourceName);
        Assert.Equal("added", history[1].ChangeType);
        Assert.Equal("CNE", history[1].SourceName);
    }
}
