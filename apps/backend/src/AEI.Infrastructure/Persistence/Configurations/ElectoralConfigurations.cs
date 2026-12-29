using AEI.Domain.Electoral;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Configurações do bounded context Electoral — entidades canónicas do
// DOMAIN_MODEL.md mapeadas às tabelas legadas (nomes PascalCase preservados;
// FKs com nome de coluna do schema actual).

public class ProvinceConfiguration : IEntityTypeConfiguration<Province>
{
    public void Configure(EntityTypeBuilder<Province> builder)
    {
        builder.ToTable("Provinces");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Code).IsRequired();
        builder.Property(x => x.Name).IsRequired();
    }
}

public class ElectionConfiguration : IEntityTypeConfiguration<Election>
{
    public void Configure(EntityTypeBuilder<Election> builder)
    {
        builder.ToTable("Elections");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Type).IsRequired();
    }
}

public class PoliticalPartyConfiguration : IEntityTypeConfiguration<PoliticalParty>
{
    public void Configure(EntityTypeBuilder<PoliticalParty> builder)
    {
        builder.ToTable("Parties");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Acronym).IsRequired();
        builder.Property(x => x.Name).IsRequired();
    }
}

public class CandidacyConfiguration : IEntityTypeConfiguration<Candidacy>
{
    public void Configure(EntityTypeBuilder<Candidacy> builder)
    {
        builder.ToTable("Candidates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.FullName).IsRequired();

        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId);

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId);
    }
}

public class ElectoralResultConfiguration : IEntityTypeConfiguration<ElectoralResult>
{
    public void Configure(EntityTypeBuilder<ElectoralResult> builder)
    {
        builder.ToTable("OfficialResults");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        // Coluna legada "CandidateId" — entidade canónica usa CandidacyId.
        builder.Property(x => x.CandidacyId).HasColumnName("CandidateId");

        builder.HasOne(x => x.Election)
            .WithMany()
            .HasForeignKey(x => x.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Province)
            .WithMany()
            .HasForeignKey(x => x.ProvinceId);

        builder.HasOne(x => x.Candidacy)
            .WithMany()
            .HasForeignKey(x => x.CandidacyId);

        // Versionamento — self-FK Supersedes (nunca UPDATE destrutivo).
        builder.HasOne(x => x.Supersedes)
            .WithMany()
            .HasForeignKey(x => x.SupersedesId);

        builder.HasIndex(x => new { x.ElectionId, x.ProvinceId, x.CandidacyId });
        builder.HasIndex(x => x.SupersedesId);
    }
}
