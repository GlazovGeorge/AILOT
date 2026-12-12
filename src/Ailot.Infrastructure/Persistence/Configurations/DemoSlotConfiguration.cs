using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="DemoSlot"/>.</summary>
public sealed class DemoSlotConfiguration : IEntityTypeConfiguration<DemoSlot>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DemoSlot> builder)
    {
        builder.ToTable("DemoSlots");
        builder.HasKey(slot => slot.Id);
        builder.Property(slot => slot.ExecutorName).HasMaxLength(DemoSlot.ExecutorNameMaxLength).IsRequired();
        builder.Property(slot => slot.Kind).IsRequired();
        builder.Property(slot => slot.StartsAtUtc).IsRequired();
        builder.Property(slot => slot.DurationMinutes).IsRequired();
        builder.Property(slot => slot.Status).IsRequired();
        builder.Property(slot => slot.CustomerName).HasMaxLength(DemoSlot.CustomerNameMaxLength);
        builder.Ignore(slot => slot.EndsAtUtc);
        builder.HasIndex(slot => slot.StartsAtUtc);
        builder.HasIndex(slot => slot.Status);
    }
}
