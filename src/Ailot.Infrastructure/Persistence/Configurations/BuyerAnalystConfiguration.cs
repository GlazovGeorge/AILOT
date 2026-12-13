using Ailot.Domain;
using Ailot.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class BuyerAnalystReportConfiguration : IEntityTypeConfiguration<BuyerAnalystReport>
{
    public void Configure(EntityTypeBuilder<BuyerAnalystReport> builder)
    {
        builder.ToTable("BuyerAnalystReports");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).ValueGeneratedNever();
        builder.Property(report => report.UserId).HasMaxLength(450);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(report => report.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(report => report.ReportJson).HasColumnType("jsonb").IsRequired();
        builder.HasIndex(report => new { report.UserId, report.CreatedAtUtc });
        builder.HasIndex(report => report.PendingExpiresAtUtc);
    }
}

internal sealed class DepartmentReportConfiguration : IEntityTypeConfiguration<DepartmentReport>
{
    public void Configure(EntityTypeBuilder<DepartmentReport> builder)
    {
        builder.ToTable("DepartmentReports");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.UserId).HasMaxLength(450).IsRequired();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(report => report.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(report => report.Department).HasMaxLength(150).IsRequired();
        builder.Property(report => report.Period).HasMaxLength(100).IsRequired();
        builder.Property(report => report.Text).HasMaxLength(8000).IsRequired();
        builder.HasIndex(report => new { report.UserId, report.CreatedAtUtc });
    }
}
