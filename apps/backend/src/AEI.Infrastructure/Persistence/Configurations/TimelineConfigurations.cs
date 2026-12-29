using AEI.Domain.Timeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Bounded context Timeline — eventos, declarações, propostas e a
// linha do tempo eleitoral (DOMAIN_MODEL.md §3/§4) nas tabelas legadas.

public class ElectionCycleConfiguration : IEntityTypeConfiguration<ElectionCycle>
{
    public void Configure(EntityTypeBuilder<ElectionCycle> builder)
    {
        builder.ToTable("ElectionCycles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();
    }
}

public class ElectionRoundConfiguration : IEntityTypeConfiguration<ElectionRound>
{
    public void Configure(EntityTypeBuilder<ElectionRound> builder)
    {
        builder.ToTable("ElectionRounds");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Number).IsRequired();

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
    }
}

public class ElectionTimelineEntryConfiguration : IEntityTypeConfiguration<ElectionTimelineEntry>
{
    public void Configure(EntityTypeBuilder<ElectionTimelineEntry> builder)
    {
        builder.ToTable("ElectionTimelineEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Date).IsRequired();
        builder.Property(x => x.Title).IsRequired();

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
    }
}

public class PoliticalEventConfiguration : IEntityTypeConfiguration<PoliticalEvent>
{
    public void Configure(EntityTypeBuilder<PoliticalEvent> builder)
    {
        builder.ToTable("PoliticalEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Date).IsRequired();
        builder.Property(x => x.Title).IsRequired();

        builder.HasMany(x => x.EntityLinks)
            .WithOne(l => l.Event)
            .HasForeignKey(l => l.EventId);
    }
}

public class EventEntityLinkConfiguration : IEntityTypeConfiguration<EventEntityLink>
{
    public void Configure(EntityTypeBuilder<EventEntityLink> builder)
    {
        builder.ToTable("EventEntityLinks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.EntityType).IsRequired();
        builder.Property(x => x.EntityReference).IsRequired();

        builder.HasOne(x => x.Event)
            .WithMany(e => e.EntityLinks)
            .HasForeignKey(x => x.EventId);
    }
}

public class PublicStatementConfiguration : IEntityTypeConfiguration<PublicStatement>
{
    public void Configure(EntityTypeBuilder<PublicStatement> builder)
    {
        builder.ToTable("PublicStatements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Statement).IsRequired();

        builder.HasOne(x => x.Person)
            .WithMany()
            .HasForeignKey(x => x.PersonId);
        builder.HasOne(x => x.Candidate)
            .WithMany()
            .HasForeignKey(x => x.CandidateId);
        builder.HasOne(x => x.Source)
            .WithMany()
            .HasForeignKey(x => x.SourceId);
    }
}

public class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> builder)
    {
        builder.ToTable("Proposals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Title).IsRequired();

        builder.HasOne(x => x.Candidate)
            .WithMany()
            .HasForeignKey(x => x.CandidateId);
        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId);
        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
        builder.HasMany(x => x.Claims)
            .WithOne(c => c.Proposal)
            .HasForeignKey(c => c.ProposalId);
    }
}

public class ProposalClaimConfiguration : IEntityTypeConfiguration<ProposalClaim>
{
    public void Configure(EntityTypeBuilder<ProposalClaim> builder)
    {
        builder.ToTable("ProposalClaims");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.Proposal)
            .WithMany(p => p.Claims)
            .HasForeignKey(x => x.ProposalId);
        builder.HasOne(x => x.SourceClaim)
            .WithMany()
            .HasForeignKey(x => x.SourceClaimId);
    }
}
