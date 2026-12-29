using AEI.Domain.Signals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Configurações do bounded context Signals — entidades canónicas do
// DOMAIN_MODEL.md §9 mapeadas às tabelas legadas (PascalCase, chaves int).

public class SocialPlatformConfiguration : IEntityTypeConfiguration<SocialPlatform>
{
    public void Configure(EntityTypeBuilder<SocialPlatform> builder)
    {
        builder.ToTable("SocialPlatforms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Code).IsRequired();
        builder.Property(x => x.Name).IsRequired();
    }
}

public class SocialPublicationConfiguration : IEntityTypeConfiguration<SocialPublication>
{
    public void Configure(EntityTypeBuilder<SocialPublication> builder)
    {
        builder.ToTable("SocialPublications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.ExternalContentId).IsRequired();
        builder.Property(x => x.ContentType).IsRequired();
        builder.Property(x => x.CollectedAt).IsRequired();

        builder.HasOne(x => x.Platform)
            .WithMany()
            .HasForeignKey(x => x.PlatformId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.PlatformId, x.PublishedAt });
        builder.HasIndex(x => x.ContentHash);
    }
}

public class PublicationEntityLinkConfiguration : IEntityTypeConfiguration<PublicationEntityLink>
{
    public void Configure(EntityTypeBuilder<PublicationEntityLink> builder)
    {
        builder.ToTable("PublicationEntityLinks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.EntityType).IsRequired();
        builder.Property(x => x.EntityReference).IsRequired();

        builder.HasOne(x => x.Publication)
            .WithMany(p => p.EntityLinks)
            .HasForeignKey(x => x.PublicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.EntityType, x.EntityReference });
    }
}

public class ContentAnalysisConfiguration : IEntityTypeConfiguration<ContentAnalysis>
{
    public void Configure(EntityTypeBuilder<ContentAnalysis> builder)
    {
        builder.ToTable("ContentAnalyses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.AnalysisType).IsRequired();
        builder.Property(x => x.AnalyzedAt).IsRequired();

        builder.HasOne(x => x.Publication)
            .WithMany(p => p.Analyses)
            .HasForeignKey(x => x.PublicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.PublicationId);
    }
}

public class AttentionMetricConfiguration : IEntityTypeConfiguration<AttentionMetric>
{
    public void Configure(EntityTypeBuilder<AttentionMetric> builder)
    {
        builder.ToTable("AttentionMetrics");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Scope).IsRequired();
        builder.Property(x => x.WindowStart).IsRequired();
        builder.Property(x => x.WindowEnd).IsRequired();

        builder.HasIndex(x => new { x.Scope, x.WindowStart });
    }
}

public class MentionTerritoryLinkConfiguration : IEntityTypeConfiguration<MentionTerritoryLink>
{
    public void Configure(EntityTypeBuilder<MentionTerritoryLink> builder)
    {
        builder.ToTable("MentionTerritoryLinks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.Publication)
            .WithMany()
            .HasForeignKey(x => x.PublicationId);
    }
}

public class CollectionRunConfiguration : IEntityTypeConfiguration<CollectionRun>
{
    public void Configure(EntityTypeBuilder<CollectionRun> builder)
    {
        builder.ToTable("CollectionRuns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.CollectorName).IsRequired();
        builder.Property(x => x.StartedAt).IsRequired();

        builder.HasOne(x => x.Platform)
            .WithMany()
            .HasForeignKey(x => x.PlatformId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.StartedAt);
    }
}

public class MonitorTargetConfiguration : IEntityTypeConfiguration<MonitorTarget>
{
    public void Configure(EntityTypeBuilder<MonitorTarget> builder)
    {
        builder.ToTable("MonitorTargets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.Reference).IsRequired();

        builder.HasOne(x => x.Platform)
            .WithMany()
            .HasForeignKey(x => x.PlatformId);

        builder.HasIndex(x => new { x.PlatformId, x.Active });
    }
}
