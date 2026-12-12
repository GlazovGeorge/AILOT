using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="PilotVariant"/>.</summary>
public sealed class PilotVariantConfiguration : IEntityTypeConfiguration<PilotVariant>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PilotVariant> builder)
    {
        builder.ToTable("PilotVariants");
        builder.HasKey(variant => variant.Id);
        builder.Property(variant => variant.Name).HasMaxLength(PilotVariant.NameMaxLength).IsRequired();
        builder.Property(variant => variant.Description).HasMaxLength(PilotVariant.DescriptionMaxLength).IsRequired();
        builder.Property(variant => variant.KpiValue).HasPrecision(18, 2).IsRequired();
        builder.Property(variant => variant.SampleSize).IsRequired();
        builder.Property(variant => variant.CreatedAtUtc).IsRequired();
        builder.Property(variant => variant.UpdatedAtUtc).IsRequired();
        builder.HasIndex(variant => new { variant.PilotId, variant.Name }).IsUnique();
    }
}
