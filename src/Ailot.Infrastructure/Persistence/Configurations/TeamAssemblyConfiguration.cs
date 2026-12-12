using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="TeamAssembly"/>.</summary>
public sealed class TeamAssemblyConfiguration : IEntityTypeConfiguration<TeamAssembly>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TeamAssembly> builder)
    {
        builder.ToTable("TeamAssemblies");
        builder.HasKey(team => team.Id);
        builder.Property(team => team.TaskTitle).HasMaxLength(TeamAssembly.TaskTitleMaxLength).IsRequired();
        builder.Property(team => team.CreatedAtUtc).IsRequired();
        builder.Property(team => team.UpdatedAtUtc).IsRequired();
        builder.HasMany(team => team.Members)
            .WithOne()
            .HasForeignKey(member => member.TeamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>EF mapping of <see cref="TeamMember"/>.</summary>
public sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");
        builder.HasKey(member => member.Id);
        builder.Property(member => member.SellerName).HasMaxLength(TeamMember.SellerNameMaxLength).IsRequired();
        builder.Property(member => member.Role).HasMaxLength(TeamMember.RoleMaxLength).IsRequired();
        builder.Property(member => member.IsLead).IsRequired();
        builder.HasIndex(member => new { member.TeamId, member.SellerName }).IsUnique();
    }
}
