using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="TaskDraft"/>.</summary>
public sealed class TaskDraftConfiguration : IEntityTypeConfiguration<TaskDraft>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaskDraft> builder)
    {
        builder.ToTable("TaskDrafts");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).HasMaxLength(500).IsRequired();
        builder.Property(t => t.Problems).HasMaxLength(4000).IsRequired();
        builder.Property(t => t.Directions).HasMaxLength(2000).IsRequired();
        builder.Property(t => t.Potential).HasMaxLength(200).IsRequired();
        builder.Property(t => t.TzText).HasMaxLength(TaskDraft.TzMaxLength);
        builder.Property(t => t.TzUpdatedAtUtc);
        builder.Property(t => t.Email).HasMaxLength(320);
        builder.Property(t => t.CreatedAtUtc).IsRequired();
    }
}
