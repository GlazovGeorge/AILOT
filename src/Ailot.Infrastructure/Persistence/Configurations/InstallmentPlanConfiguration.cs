using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="InstallmentPlan"/>.</summary>
public sealed class InstallmentPlanConfiguration : IEntityTypeConfiguration<InstallmentPlan>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InstallmentPlan> builder)
    {
        builder.ToTable("InstallmentPlans");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.PartnerName).HasMaxLength(InstallmentPlan.PartnerNameMaxLength).IsRequired();
        builder.Property(p => p.TotalKopecks).IsRequired();
        builder.Property(p => p.DownPaymentPercent).IsRequired();
        builder.Property(p => p.DownPaymentKopecks).IsRequired();
        builder.Property(p => p.Months).IsRequired();
        builder.Property(p => p.CreatedAtUtc).IsRequired();
        builder.HasIndex(p => p.PilotId);
        builder.HasMany(p => p.Payments)
            .WithOne()
            .HasForeignKey(payment => payment.PlanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>EF mapping of <see cref="InstallmentPayment"/>.</summary>
public sealed class InstallmentPaymentConfiguration : IEntityTypeConfiguration<InstallmentPayment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InstallmentPayment> builder)
    {
        builder.ToTable("InstallmentPayments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.DueDate).IsRequired();
        builder.Property(p => p.AmountKopecks).IsRequired();
        builder.Property(p => p.Status).IsRequired();
        builder.HasIndex(p => new { p.PlanId, p.Sequence }).IsUnique();
    }
}
