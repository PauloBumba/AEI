using AEI.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Bounded context People — núcleo identitário (DOMAIN_MODEL.md §2):
// Person ≠ Candidacy ≠ cargo. Tabelas legadas PascalCase, chaves int.

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("People");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.FullName).IsRequired();
    }
}

public class BiographySectionConfiguration : IEntityTypeConfiguration<BiographySection>
{
    public void Configure(EntityTypeBuilder<BiographySection> builder)
    {
        builder.ToTable("BiographySections");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Section).IsRequired();
        builder.Property(x => x.Content).IsRequired();

        builder.HasOne(x => x.Person)
            .WithMany(p => p.BiographySections)
            .HasForeignKey(x => x.PersonId);
    }
}

public class PoliticalPositionConfiguration : IEntityTypeConfiguration<PoliticalPosition>
{
    public void Configure(EntityTypeBuilder<PoliticalPosition> builder)
    {
        builder.ToTable("PoliticalPositions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Position).IsRequired();

        builder.HasOne(x => x.Person)
            .WithMany(p => p.Positions)
            .HasForeignKey(x => x.PersonId);
    }
}

public class MandateConfiguration : IEntityTypeConfiguration<Mandate>
{
    public void Configure(EntityTypeBuilder<Mandate> builder)
    {
        builder.ToTable("Mandates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Office).IsRequired();

        builder.HasOne(x => x.Person)
            .WithMany(p => p.Mandates)
            .HasForeignKey(x => x.PersonId);
        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
    }
}

public class PartyMembershipConfiguration : IEntityTypeConfiguration<PartyMembership>
{
    public void Configure(EntityTypeBuilder<PartyMembership> builder)
    {
        builder.ToTable("PartyMemberships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.Person)
            .WithMany(p => p.Memberships)
            .HasForeignKey(x => x.PersonId);
        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId);
    }
}

public class ElectionCandidacyConfiguration : IEntityTypeConfiguration<ElectionCandidacy>
{
    public void Configure(EntityTypeBuilder<ElectionCandidacy> builder)
    {
        builder.ToTable("Candidacies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Status).IsRequired();

        builder.HasOne(x => x.Person)
            .WithMany(p => p.Candidacies)
            .HasForeignKey(x => x.PersonId);
        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId);
        builder.HasOne(x => x.Coalition)
            .WithMany()
            .HasForeignKey(x => x.CoalitionId);
    }
}

public class PartyHistoryConfiguration : IEntityTypeConfiguration<PartyHistory>
{
    public void Configure(EntityTypeBuilder<PartyHistory> builder)
    {
        builder.ToTable("PartyHistories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.EventType).IsRequired();
        builder.Property(x => x.Description).IsRequired();

        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId);
    }
}

public class CoalitionConfiguration : IEntityTypeConfiguration<Coalition>
{
    public void Configure(EntityTypeBuilder<Coalition> builder)
    {
        builder.ToTable("Coalitions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
        builder.HasMany(x => x.Members)
            .WithOne(m => m.Coalition)
            .HasForeignKey(m => m.CoalitionId);
    }
}

public class CoalitionMemberConfiguration : IEntityTypeConfiguration<CoalitionMember>
{
    public void Configure(EntityTypeBuilder<CoalitionMember> builder)
    {
        builder.ToTable("CoalitionMembers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.Coalition)
            .WithMany(c => c.Members)
            .HasForeignKey(x => x.CoalitionId);
        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId);
    }
}
