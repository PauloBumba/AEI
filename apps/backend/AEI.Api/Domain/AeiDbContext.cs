using Microsoft.EntityFrameworkCore;

namespace AEI.Api.Domain;

public partial class AeiDbContext(DbContextOptions<AeiDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SocialPublication>()
            .HasIndex(p => new { p.PlatformId, p.ExternalContentId })
            .IsUnique();
        modelBuilder.Entity<SocialPublication>()
            .HasIndex(p => p.ContentHash);
        modelBuilder.Entity<SocialPublication>()
            .HasIndex(p => p.PublishedAt);
        modelBuilder.Entity<MonitorTarget>()
            .HasIndex(t => new { t.PlatformId, t.Kind, t.Reference });
        modelBuilder.Entity<OfficialResult>()
            .HasIndex(r => new { r.ElectionId, r.ProvinceId, r.CandidateId });
        modelBuilder.Entity<CollectionRun>()
            .HasIndex(r => new { r.PlatformId, r.StartedAt });
        modelBuilder.Entity<AttentionMetric>()
            .HasIndex(m => new { m.Scope, m.WindowStart });
        modelBuilder.Entity<PredictionEstimate>()
            .HasIndex(e => new { e.RunId, e.CandidateId, e.ProvinceCode });
        modelBuilder.Entity<TextEmbedding>()
            .HasIndex(e => new { e.OwnerType, e.OwnerId });
    }
}
