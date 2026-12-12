using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="EscrowMilestone"/>.</summary>
public sealed class EscrowMilestoneConfiguration : IEntityTypeConfiguration<EscrowMilestone>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EscrowMilestone> builder)
    {
        builder.ToTable("EscrowMilestones");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Title).HasMaxLength(EscrowMilestone.TitleMaxLength).IsRequired();
        builder.Property(m => m.AmountKopecks).IsRequired();
        builder.Property(m => m.Status).IsRequired();
        builder.Property(m => m.UnlockedAtUtc);
        builder.Property(m => m.PaidAtUtc);
        builder.HasIndex(m => new { m.EscrowId, m.Sequence }).IsUnique();
        builder.HasOne<Escrow>()
            .WithMany(e => e.Milestones)
            .HasForeignKey(m => m.EscrowId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
