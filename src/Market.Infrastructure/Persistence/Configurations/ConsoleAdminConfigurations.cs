using Market.Infrastructure.ConsoleAdmin;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class ConsoleRoleConfiguration : IEntityTypeConfiguration<ConsoleRole>
{
    public void Configure(EntityTypeBuilder<ConsoleRole> builder)
    {
        builder.ToTable("ConsoleRoles");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.Property(x => x.IsProtected).IsRequired();

        builder.UseXminConcurrencyToken();
    }
}

internal sealed class ConsoleRolePermissionConfiguration : IEntityTypeConfiguration<ConsoleRolePermission>
{
    public void Configure(EntityTypeBuilder<ConsoleRolePermission> builder)
    {
        builder.ToTable("ConsoleRolePermissions");
        builder.HasKey(x => x.Id);

        builder.HasOne<ConsoleRole>().WithMany()
            .HasForeignKey(x => x.ConsoleRoleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.Property(x => x.PermissionKey).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => new { x.ConsoleRoleId, x.PermissionKey }).IsUnique();
    }
}

internal sealed class ConsoleRoleAssignmentConfiguration : IEntityTypeConfiguration<ConsoleRoleAssignment>
{
    public void Configure(EntityTypeBuilder<ConsoleRoleAssignment> builder)
    {
        builder.ToTable("ConsoleRoleAssignments");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId).HasMaxLength(450);

        builder.HasOne<ConsoleRole>().WithMany()
            .HasForeignKey(x => x.ConsoleRoleId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.Property(x => x.UserName).HasMaxLength(200).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ObjectType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ObjectId).HasMaxLength(100);
        builder.Property(x => x.Description).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.HasIndex(x => x.CreatedAtUtc);
        builder.HasIndex(x => new { x.ObjectType, x.ObjectId });
    }
}

internal sealed class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.ToTable("Settings");
        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).HasMaxLength(100);

        builder.Property(x => x.Value).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedByUserId).HasMaxLength(450);
    }
}
