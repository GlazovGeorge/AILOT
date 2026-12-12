using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ModerationItem"/>.</summary>
public sealed class ModerationItemConfiguration : IEntityTypeConfiguration<ModerationItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ModerationItem> builder)
    {
        builder.ToTable("ModerationItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Kind).IsRequired();
        builder.Property(item => item.Title).HasMaxLength(ModerationItem.TitleMaxLength).IsRequired();
        builder.Property(item => item.Content).HasMaxLength(ModerationItem.ContentMaxLength).IsRequired();
        builder.Property(item => item.Status).IsRequired();
        builder.Property(item => item.ModelHint).HasMaxLength(ModerationItem.ModelHintMaxLength);
        builder.Property(item => item.ProposedVerdict).HasMaxLength(40);
        builder.Property(item => item.CreatedAtUtc).IsRequired();
        builder.Property(item => item.UpdatedAtUtc).IsRequired();
        builder.HasIndex(item => item.Status);
    }
}
