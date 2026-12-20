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
    public DbSet<CollectionRun> CollectionRuns => Set<CollectionRun>();
}
