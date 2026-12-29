using AEI.Domain.Predictions;
using AEI.Domain.Research;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Bounded context Research — sessões/queries/respostas/citações do
// Research Desk + leituras de previsão, sondagens e providers de IA,
// tudo mapeado às tabelas legadas (PascalCase, chaves int).

public class ResearchSessionConfiguration : IEntityTypeConfiguration<ResearchSession>
{
    public void Configure(EntityTypeBuilder<ResearchSession> builder)
    {
        builder.ToTable("ResearchSessions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.StartedAt).IsRequired();
    }
}

public class ResearchQueryConfiguration : IEntityTypeConfiguration<ResearchQuery>
{
    public void Configure(EntityTypeBuilder<ResearchQuery> builder)
    {
        builder.ToTable("ResearchQueries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Question).IsRequired();
        builder.Property(x => x.AskedAt).IsRequired();

        builder.HasOne(x => x.Session)
            .WithMany(s => s.Queries)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Answer)
            .WithOne(a => a.Query)
            .HasForeignKey<ResearchAnswer>(a => a.QueryId);
    }
}

public class ResearchAnswerConfiguration : IEntityTypeConfiguration<ResearchAnswer>
{
    public void Configure(EntityTypeBuilder<ResearchAnswer> builder)
    {
        builder.ToTable("ResearchAnswers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Answer).IsRequired();
        builder.Property(x => x.AnsweredAt).IsRequired();

        builder.HasMany(x => x.Citations)
            .WithOne(c => c.Answer)
            .HasForeignKey(c => c.AnswerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ResearchCitationConfiguration : IEntityTypeConfiguration<ResearchCitation>
{
    public void Configure(EntityTypeBuilder<ResearchCitation> builder)
    {
        builder.ToTable("ResearchCitations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.TargetType).IsRequired();
    }
}

public class AiProviderConfiguration : IEntityTypeConfiguration<AiProvider>
{
    public void Configure(EntityTypeBuilder<AiProvider> builder)
    {
        builder.ToTable("AiProviders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Kind).IsRequired();
    }
}

public class PredictionModelConfiguration : IEntityTypeConfiguration<PredictionModel>
{
    public void Configure(EntityTypeBuilder<PredictionModel> builder)
    {
        builder.ToTable("PredictionModels");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Version).IsRequired();
        builder.Property(x => x.Methodology).IsRequired();
    }
}

public class PredictionRunConfiguration : IEntityTypeConfiguration<PredictionRun>
{
    public void Configure(EntityTypeBuilder<PredictionRun> builder)
    {
        builder.ToTable("PredictionRuns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.RunAt).IsRequired();

        builder.HasOne(x => x.Model)
            .WithMany()
            .HasForeignKey(x => x.ModelId);

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);

        builder.HasMany(x => x.Estimates)
            .WithOne(e => e.Run)
            .HasForeignKey(e => e.RunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PredictionEstimateConfiguration : IEntityTypeConfiguration<PredictionEstimate>
{
    public void Configure(EntityTypeBuilder<PredictionEstimate> builder)
    {
        builder.ToTable("PredictionEstimates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        // Coluna legada "CandidateId" — entidade canónica usa CandidacyId.
        builder.Property(x => x.CandidacyId).HasColumnName("CandidateId");

        builder.HasOne(x => x.Candidacy)
            .WithMany()
            .HasForeignKey(x => x.CandidacyId);

        builder.HasIndex(x => x.RunId);
    }
}

public class PredictionScenarioConfiguration : IEntityTypeConfiguration<PredictionScenario>
{
    public void Configure(EntityTypeBuilder<PredictionScenario> builder)
    {
        builder.ToTable("PredictionScenarios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();

        builder.HasOne(x => x.Run)
            .WithMany()
            .HasForeignKey(x => x.RunId);

        builder.HasIndex(x => x.RunId);
    }
}

public class BacktestResultConfiguration : IEntityTypeConfiguration<BacktestResult>
{
    public void Configure(EntityTypeBuilder<BacktestResult> builder)
    {
        builder.ToTable("BacktestResults");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Metric).IsRequired();

        builder.HasOne(x => x.Model)
            .WithMany()
            .HasForeignKey(x => x.ModelId);

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);

        builder.HasIndex(x => x.ModelId);
    }
}

public class PollingSurveyConfiguration : IEntityTypeConfiguration<PollingSurvey>
{
    public void Configure(EntityTypeBuilder<PollingSurvey> builder)
    {
        builder.ToTable("PollingSurveys");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Pollster).IsRequired();

        builder.HasMany(x => x.Results)
            .WithOne(r => r.Survey)
            .HasForeignKey(r => r.SurveyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PollingResultConfiguration : IEntityTypeConfiguration<PollingResult>
{
    public void Configure(EntityTypeBuilder<PollingResult> builder)
    {
        builder.ToTable("PollingResults");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        // Coluna legada "CandidateId".
        builder.Property(x => x.CandidacyId).HasColumnName("CandidateId");

        builder.HasOne(x => x.Candidacy)
            .WithMany()
            .HasForeignKey(x => x.CandidacyId);

        builder.HasIndex(x => x.SurveyId);
    }
}
