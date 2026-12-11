using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="MicroTask"/>.</summary>
public sealed class MicroTaskConfiguration : IEntityTypeConfiguration<MicroTask>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MicroTask> builder)
    {
        builder.ToTable("MicroTasks");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).HasMaxLength(MicroTask.TitleMaxLength).IsRequired();
        builder.Property(t => t.Result).HasMaxLength(MicroTask.TextMaxLength).IsRequired();
        builder.Property(t => t.Criteria).HasMaxLength(MicroTask.TextMaxLength).IsRequired();
        builder.Property(t => t.PriceKopecks).IsRequired();
        builder.Property(t => t.Days).IsRequired();
        builder.Property(t => t.Status).IsRequired();
        builder.Property(t => t.Assignee).HasMaxLength(200);
        builder.Property(t => t.Comment).HasMaxLength(1000);
        builder.Property(t => t.CreatedAtUtc).IsRequired();
    }
}
