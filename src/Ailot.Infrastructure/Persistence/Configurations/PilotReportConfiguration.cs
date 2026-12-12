using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="PilotReport"/>.</summary>
public sealed class PilotReportConfiguration : IEntityTypeConfiguration<PilotReport>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PilotReport> builder)
    {
        builder.ToTable("PilotReports");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Title).HasMaxLength(PilotReport.TitleMaxLength).IsRequired();
        builder.Property(report => report.Baseline).HasMaxLength(PilotReport.BaselineMaxLength).IsRequired();
        builder.Property(report => report.Kpi).HasMaxLength(PilotReport.KpiMaxLength).IsRequired();
        builder.Property(report => report.Conclusion).HasMaxLength(PilotReport.ConclusionMaxLength).IsRequired();
        builder.Property(report => report.CustomerSignedAtUtc).IsRequired();
        builder.Property(report => report.ExecutorSignedAtUtc).IsRequired();
        builder.Property(report => report.PublishedAtUtc).IsRequired();
        builder.HasIndex(report => report.PilotId).IsUnique();
    }
}
