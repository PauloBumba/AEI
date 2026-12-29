using AEI.Domain.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Bounded context Knowledge — documentos, fontes, claims e embeddings
// (DOMAIN_MODEL.md §4/§6) mapeados às tabelas legadas.

public class DataSourceConfiguration : IEntityTypeConfiguration<DataSource>
{
    public void Configure(EntityTypeBuilder<DataSource> builder)
    {
        builder.ToTable("DataSources");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Kind).IsRequired();
    }
}

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Title).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.Source)
            .WithMany()
            .HasForeignKey(x => x.SourceId);

        builder.HasMany(x => x.Versions)
            .WithOne(v => v.Document)
            .HasForeignKey(v => v.DocumentId);
    }
}

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public void Configure(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable("DocumentVersions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Version).IsRequired();

        builder.HasOne(x => x.Document)
            .WithMany(d => d.Versions)
            .HasForeignKey(x => x.DocumentId);
    }
}

public class SourceClaimConfiguration : IEntityTypeConfiguration<SourceClaim>
{
    public void Configure(EntityTypeBuilder<SourceClaim> builder)
    {
        builder.ToTable("SourceClaims");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Claim).IsRequired();
        builder.Property(x => x.VerificationStatus).IsRequired();

        builder.HasOne(x => x.Source)
            .WithMany()
            .HasForeignKey(x => x.SourceId);
    }
}

public class TextEmbeddingConfiguration : IEntityTypeConfiguration<TextEmbedding>
{
    public void Configure(EntityTypeBuilder<TextEmbedding> builder)
    {
        builder.ToTable("TextEmbeddings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.OwnerType).IsRequired();
        builder.Property(x => x.Model).IsRequired();
        builder.Property(x => x.EmbeddingJson).IsRequired();
    }
}

public class ExtractionConfiguration : IEntityTypeConfiguration<Extraction>
{
    public void Configure(EntityTypeBuilder<Extraction> builder)
    {
        builder.ToTable("Extractions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.ExtractionType).IsRequired();
        builder.Property(x => x.ExtractedAt).IsRequired();

        builder.HasOne(x => x.Version)
            .WithMany()
            .HasForeignKey(x => x.DocumentVersionId);
    }
}

public class ValidationRecordConfiguration : IEntityTypeConfiguration<ValidationRecord>
{
    public void Configure(EntityTypeBuilder<ValidationRecord> builder)
    {
        builder.ToTable("ValidationRecords");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.EntityType).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ReviewedAt).IsRequired();
    }
}

public class DocumentSourceConfiguration : IEntityTypeConfiguration<DocumentSource>
{
    public void Configure(EntityTypeBuilder<DocumentSource> builder)
    {
        builder.ToTable("DocumentSources");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.Document)
            .WithMany()
            .HasForeignKey(x => x.DocumentId);
        builder.HasOne(x => x.Source)
            .WithMany()
            .HasForeignKey(x => x.SourceId);
    }
}

public class SourceAccessPolicyConfiguration : IEntityTypeConfiguration<SourceAccessPolicy>
{
    public void Configure(EntityTypeBuilder<SourceAccessPolicy> builder)
    {
        builder.ToTable("SourceAccessPolicies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Policy).IsRequired();

        builder.HasOne(x => x.Source)
            .WithMany()
            .HasForeignKey(x => x.SourceId);
    }
}

public class SourceCollectionConfiguration : IEntityTypeConfiguration<SourceCollection>
{
    public void Configure(EntityTypeBuilder<SourceCollection> builder)
    {
        builder.ToTable("SourceCollections");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.StartedAt).IsRequired();

        builder.HasOne(x => x.Source)
            .WithMany()
            .HasForeignKey(x => x.SourceId);
    }
}

public class SourceUpdateHistoryConfiguration : IEntityTypeConfiguration<SourceUpdateHistory>
{
    public void Configure(EntityTypeBuilder<SourceUpdateHistory> builder)
    {
        builder.ToTable("SourceUpdateHistories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.ChangeType).IsRequired();
        builder.Property(x => x.At).IsRequired();

        builder.HasOne(x => x.Source)
            .WithMany(s => s.UpdateHistory)
            .HasForeignKey(x => x.SourceId);
    }
}
