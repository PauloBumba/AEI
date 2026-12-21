using Microsoft.EntityFrameworkCore;

namespace AEI.Api.Domain;

public partial class AeiDbContext
{
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<Election> Elections => Set<Election>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Coalition> Coalitions => Set<Coalition>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<OfficialResult> OfficialResults => Set<OfficialResult>();
    public DbSet<SocialPlatform> SocialPlatforms => Set<SocialPlatform>();
    public DbSet<MonitorTarget> MonitorTargets => Set<MonitorTarget>();
    public DbSet<SocialPublication> SocialPublications => Set<SocialPublication>();
    public DbSet<PublicationEntityLink> PublicationEntityLinks => Set<PublicationEntityLink>();
    public DbSet<ContentAnalysis> ContentAnalyses => Set<ContentAnalysis>();
    public DbSet<AttentionMetric> AttentionMetrics => Set<AttentionMetric>();
    public DbSet<PredictionModel> PredictionModels => Set<PredictionModel>();
    public DbSet<PredictionRun> PredictionRuns => Set<PredictionRun>();
    public DbSet<PredictionEstimate> PredictionEstimates => Set<PredictionEstimate>();
    public DbSet<PredictionScenario> PredictionScenarios => Set<PredictionScenario>();
    public DbSet<BacktestResult> BacktestResults => Set<BacktestResult>();
    public DbSet<PollingSurvey> PollingSurveys => Set<PollingSurvey>();
    public DbSet<PollingResult> PollingResults => Set<PollingResult>();
    public DbSet<CollectionRun> CollectionRuns => Set<CollectionRun>();

    // Pessoas e mandatos
    public DbSet<Person> People => Set<Person>();
    public DbSet<BiographySection> BiographySections => Set<BiographySection>();
    public DbSet<PartyMembership> PartyMemberships => Set<PartyMembership>();
    public DbSet<Mandate> Mandates => Set<Mandate>();

    // Ciclo eleitoral
    public DbSet<ElectionTimelineEntry> ElectionTimelineEntries => Set<ElectionTimelineEntry>();
    public DbSet<Proposal> Proposals => Set<Proposal>();

    // Fontes e proveniência
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<SourceClaim> SourceClaims => Set<SourceClaim>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<TextEmbedding> TextEmbeddings => Set<TextEmbedding>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<Extraction> Extractions => Set<Extraction>();
    public DbSet<ValidationRecord> ValidationRecords => Set<ValidationRecord>();

    // Geografia
    public DbSet<GeographicUnit> GeographicUnits => Set<GeographicUnit>();
    public DbSet<TerritoryVersion> TerritoryVersions => Set<TerritoryVersion>();
    public DbSet<TerritorialMapping> TerritorialMappings => Set<TerritorialMapping>();

    // Investigação
    public DbSet<ResearchSession> ResearchSessions => Set<ResearchSession>();
    public DbSet<ResearchQuery> ResearchQueries => Set<ResearchQuery>();
    public DbSet<ResearchAnswer> ResearchAnswers => Set<ResearchAnswer>();
    public DbSet<ResearchCitation> ResearchCitations => Set<ResearchCitation>();

    // Governança
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Providers de IA (admin configura; fallback por Priority)
    public DbSet<AiProvider> AiProviders => Set<AiProvider>();

    // Mensageria
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    // Complemento do modelo completo
    public DbSet<Candidacy> Candidacies => Set<Candidacy>();
    public DbSet<PoliticalPosition> PoliticalPositions => Set<PoliticalPosition>();
    public DbSet<CoalitionMember> CoalitionMembers => Set<CoalitionMember>();
    public DbSet<PartyHistory> PartyHistories => Set<PartyHistory>();
    public DbSet<ElectionCycle> ElectionCycles => Set<ElectionCycle>();
    public DbSet<ElectionRound> ElectionRounds => Set<ElectionRound>();
    public DbSet<ProposalClaim> ProposalClaims => Set<ProposalClaim>();
    public DbSet<SourceAccessPolicy> SourceAccessPolicies => Set<SourceAccessPolicy>();
    public DbSet<SourceCollection> SourceCollections => Set<SourceCollection>();
    public DbSet<SourceUpdateHistory> SourceUpdateHistories => Set<SourceUpdateHistory>();
    public DbSet<DocumentSource> DocumentSources => Set<DocumentSource>();
    public DbSet<PoliticalEvent> PoliticalEvents => Set<PoliticalEvent>();
    public DbSet<EventEntityLink> EventEntityLinks => Set<EventEntityLink>();
    public DbSet<PublicStatement> PublicStatements => Set<PublicStatement>();
    public DbSet<MentionTerritoryLink> MentionTerritoryLinks => Set<MentionTerritoryLink>();
    public DbSet<AnonymousUsageRecord> AnonymousUsageRecords => Set<AnonymousUsageRecord>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<PublicationStatusRecord> PublicationStatusRecords => Set<PublicationStatusRecord>();
}
