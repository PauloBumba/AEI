using System.Reflection;
using AEI.BuildingBlocks.Domain;
using AEI.Domain.Electoral;
using AEI.Domain.Entities;
using AEI.Domain.Governance;
using AEI.Domain.Knowledge;
using AEI.Domain.People;
using AEI.Domain.Predictions;
using AEI.Domain.Research;
using AEI.Domain.Signals;
using AEI.Domain.Territorial;
using AEI.Domain.Timeline;
using AEI.Infrastructure.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Persistence;

/// <summary>
/// DbContext do núcleo. Os bounded contexts do observatório (Electoral,
/// Research, Signals, Knowledge) adicionam os seus DbSets e configurações
/// aqui à medida que migram — o schema actual do legado é preservado
/// tabela a tabela.
/// </summary>
public class AeiDbContext : IdentityDbContext<AeiUser, IdentityRole<Guid>, Guid>, IUnitOfWork
{
    private readonly IMediator? _mediator;

    public AeiDbContext(DbContextOptions<AeiDbContext> options, IMediator? mediator = null)
        : base(options)
    {
        _mediator = mediator;
    }

    // Outbox/Inbox — garantia de eventos de integração (mesma transação
    // dos dados de negócio; ver docs/adr ADR outbox).
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    // Electoral — entidades canónicas do DOMAIN_MODEL.md mapeadas às
    // tabelas legadas (PascalCase, chaves int).
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<Election> Elections => Set<Election>();
    public DbSet<PoliticalParty> PoliticalParties => Set<PoliticalParty>();
    public DbSet<Candidacy> Candidacies => Set<Candidacy>();
    public DbSet<ElectoralResult> ElectoralResults => Set<ElectoralResult>();

    // Signals — sinais públicos (DOMAIN_MODEL.md §9) mapeados às
    // tabelas legadas. SocialPublication/ContentAnalysis append-only.
    public DbSet<SocialPlatform> SocialPlatforms => Set<SocialPlatform>();
    public DbSet<SocialPublication> SocialPublications => Set<SocialPublication>();
    public DbSet<PublicationEntityLink> PublicationEntityLinks => Set<PublicationEntityLink>();
    public DbSet<ContentAnalysis> ContentAnalyses => Set<ContentAnalysis>();
    public DbSet<AttentionMetric> AttentionMetrics => Set<AttentionMetric>();
    public DbSet<MentionTerritoryLink> MentionTerritoryLinks => Set<MentionTerritoryLink>();
    public DbSet<CollectionRun> CollectionRuns => Set<CollectionRun>();
    public DbSet<MonitorTarget> MonitorTargets => Set<MonitorTarget>();

    // Knowledge — documentos, fontes, claims, embeddings (legado).
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<SourceClaim> SourceClaims => Set<SourceClaim>();
    public DbSet<TextEmbedding> TextEmbeddings => Set<TextEmbedding>();
    public DbSet<Extraction> Extractions => Set<Extraction>();
    public DbSet<ValidationRecord> ValidationRecords => Set<ValidationRecord>();
    public DbSet<DocumentSource> DocumentSources => Set<DocumentSource>();
    public DbSet<SourceAccessPolicy> SourceAccessPolicies => Set<SourceAccessPolicy>();
    public DbSet<SourceCollection> SourceCollections => Set<SourceCollection>();
    public DbSet<SourceUpdateHistory> SourceUpdateHistories => Set<SourceUpdateHistory>();

    // Territorial — unidades geográficas, vigências e correspondências.
    public DbSet<GeographicUnit> GeographicUnits => Set<GeographicUnit>();
    public DbSet<TerritoryVersion> TerritoryVersions => Set<TerritoryVersion>();
    public DbSet<TerritorialMapping> TerritorialMappings => Set<TerritorialMapping>();

    // Governance — auditoria, publicação e RBAC de domínio (legado).
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PublicationStatusRecord> PublicationStatusRecords => Set<PublicationStatusRecord>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserInvite> UserInvites => Set<UserInvite>();
    public DbSet<UserInviteRole> UserInviteRoles => Set<UserInviteRole>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    // People — núcleo identitário: pessoas, mandatos, vínculos,
    // candidaturas formais, história partidária e coligações (legado).
    public DbSet<Person> People => Set<Person>();
    public DbSet<BiographySection> BiographySections => Set<BiographySection>();
    public DbSet<PoliticalPosition> PoliticalPositions => Set<PoliticalPosition>();
    public DbSet<Mandate> Mandates => Set<Mandate>();
    public DbSet<PartyMembership> PartyMemberships => Set<PartyMembership>();
    public DbSet<ElectionCandidacy> ElectionCandidacies => Set<ElectionCandidacy>();
    public DbSet<PartyHistory> PartyHistories => Set<PartyHistory>();
    public DbSet<Coalition> Coalitions => Set<Coalition>();
    public DbSet<CoalitionMember> CoalitionMembers => Set<CoalitionMember>();

    // Timeline — eventos políticos, declarações, propostas e marcos
    // eleitorais datados (legado).
    public DbSet<ElectionCycle> ElectionCycles => Set<ElectionCycle>();
    public DbSet<ElectionRound> ElectionRounds => Set<ElectionRound>();
    public DbSet<ElectionTimelineEntry> ElectionTimelineEntries => Set<ElectionTimelineEntry>();
    public DbSet<PoliticalEvent> PoliticalEvents => Set<PoliticalEvent>();
    public DbSet<EventEntityLink> EventEntityLinks => Set<EventEntityLink>();
    public DbSet<PublicStatement> PublicStatements => Set<PublicStatement>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<ProposalClaim> ProposalClaims => Set<ProposalClaim>();

    // Research — Research Desk + providers de IA + previsões/sondagens
    // (leituras do pipeline; escritas entram com os respectivos contextos).
    public DbSet<ResearchSession> ResearchSessions => Set<ResearchSession>();
    public DbSet<ResearchQuery> ResearchQueries => Set<ResearchQuery>();
    public DbSet<ResearchAnswer> ResearchAnswers => Set<ResearchAnswer>();
    public DbSet<ResearchCitation> ResearchCitations => Set<ResearchCitation>();
    public DbSet<AiProvider> AiProviders => Set<AiProvider>();

    // Predictions — modelo preditivo + sondagens (Entrega 8; leitura).
    public DbSet<PredictionModel> PredictionModels => Set<PredictionModel>();
    public DbSet<PredictionRun> PredictionRuns => Set<PredictionRun>();
    public DbSet<PredictionEstimate> PredictionEstimates => Set<PredictionEstimate>();
    public DbSet<PredictionScenario> PredictionScenarios => Set<PredictionScenario>();
    public DbSet<BacktestResult> BacktestResults => Set<BacktestResult>();
    public DbSet<PollingSurvey> PollingSurveys => Set<PollingSurvey>();
    public DbSet<PollingResult> PollingResults => Set<PollingResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditFields();

        if (_mediator != null)
            await _mediator.DispatchDomainEventsAsync(this);

        return await base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditFields()
    {
        foreach (var entry in ChangeTracker.Entries<AEI.Domain.Common.Entities.Entity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreateDateTime = entry.Entity.CreateDateTime == default
                    ? AEI.Domain.Common.AppTimeProvider.Current.GetUtcNow().UtcDateTime
                    : entry.Entity.CreateDateTime;
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.UpdateDateTime = AEI.Domain.Common.AppTimeProvider.Current.GetUtcNow().UtcDateTime;
        }
    }
}
