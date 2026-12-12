using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="SolutionAudit"/>.</summary>
public sealed class SolutionAuditConfiguration : IEntityTypeConfiguration<SolutionAudit>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SolutionAudit> builder)
    {
        builder.ToTable("SolutionAudits");
        builder.HasKey(audit => audit.Id);
        builder.Property(audit => audit.ProductId).IsRequired();
        builder.Property(audit => audit.SellerId).IsRequired();
        builder.Property(audit => audit.PriceKopecks).IsRequired();
        builder.Property(audit => audit.Status).IsRequired();
        builder.Property(audit => audit.OrderedAtUtc).IsRequired();
        builder.Property(audit => audit.UpdatedAtUtc).IsRequired();
        builder.Property(audit => audit.Findings).HasMaxLength(SolutionAudit.FindingsMaxLength);
        builder.Property(audit => audit.Report).HasMaxLength(SolutionAudit.ReportMaxLength);
        builder.HasIndex(audit => new { audit.ProductId, audit.Status });
    }
}
