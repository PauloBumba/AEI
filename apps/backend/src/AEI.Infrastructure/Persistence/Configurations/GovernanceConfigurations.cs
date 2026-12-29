using AEI.Domain.Governance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AEI.Infrastructure.Persistence.Configurations;

// Bounded context Governance — auditoria, estado de publicação e RBAC
// de domínio (DOMAIN_MODEL.md §7) nas tabelas legadas.

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Actor).IsRequired();
        builder.Property(x => x.Action).IsRequired();
        builder.Property(x => x.EntityType).IsRequired();
        builder.Property(x => x.At).IsRequired();
    }
}

public class PublicationStatusRecordConfiguration : IEntityTypeConfiguration<PublicationStatusRecord>
{
    public void Configure(EntityTypeBuilder<PublicationStatusRecord> builder)
    {
        builder.ToTable("PublicationStatusRecords");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.EntityType).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ChangedAt).IsRequired();
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();
    }
}

public class UserInviteConfiguration : IEntityTypeConfiguration<UserInvite>
{
    public void Configure(EntityTypeBuilder<UserInvite> builder)
    {
        builder.ToTable("UserInvites");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Email).IsRequired();
        builder.Property(x => x.TokenHash).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasConversion<string>();
        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.CreatedBy).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.Email, x.Status });

        builder.HasMany(x => x.RoleAssignments)
            .WithOne()
            .HasForeignKey(x => x.UserInviteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UserInviteRoleConfiguration : IEntityTypeConfiguration<UserInviteRole>
{
    public void Configure(EntityTypeBuilder<UserInviteRole> builder)
    {
        builder.ToTable("UserInviteRoles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserInviteId).IsRequired();
        builder.Property(x => x.Role).IsRequired().HasMaxLength(50);

        builder.HasIndex(x => new { x.UserInviteId, x.Role }).IsUnique();
    }
}

public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired();

        builder.HasOne(x => x.Role)
            .WithMany(r => r.Permissions)
            .HasForeignKey(x => x.RoleId);
    }
}
