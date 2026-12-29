using AEI.Domain.Territorial;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Bounded context Territorial — unidades geográficas, vigências e
// correspondências históricas (DOMAIN_MODEL.md §5) nas tabelas legadas.

public class GeographicUnitConfiguration : IEntityTypeConfiguration<GeographicUnit>
{
    public void Configure(EntityTypeBuilder<GeographicUnit> builder)
    {
        builder.ToTable("GeographicUnits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Code).IsRequired();
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Level).IsRequired();

        builder.HasOne(x => x.Parent)
            .WithMany(p => p.Children)
            .HasForeignKey(x => x.ParentId);
    }
}

public class TerritoryVersionConfiguration : IEntityTypeConfiguration<TerritoryVersion>
{
    public void Configure(EntityTypeBuilder<TerritoryVersion> builder)
    {
        builder.ToTable("TerritoryVersions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.ValidFrom).IsRequired();

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId);
    }
}

public class TerritorialMappingConfiguration : IEntityTypeConfiguration<TerritorialMapping>
{
    public void Configure(EntityTypeBuilder<TerritorialMapping> builder)
    {
        builder.ToTable("TerritorialMappings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.FromCode).IsRequired();
        builder.Property(x => x.ToCode).IsRequired();
        builder.Property(x => x.MappingType).IsRequired();
        builder.Property(x => x.EffectiveFrom).IsRequired();
    }
}
