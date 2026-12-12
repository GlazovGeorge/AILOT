using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="FraudSignal"/>.</summary>
public sealed class FraudSignalConfiguration : IEntityTypeConfiguration<FraudSignal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FraudSignal> builder)
    {
        builder.ToTable("FraudSignals");
        builder.HasKey(signal => signal.Id);
        builder.Property(signal => signal.Kind).IsRequired();
        builder.Property(signal => signal.Subject).HasMaxLength(FraudSignal.SubjectMaxLength).IsRequired();
        builder.Property(signal => signal.RiskScore).IsRequired();
        builder.Property(signal => signal.Details).HasMaxLength(FraudSignal.DetailsMaxLength).IsRequired();
        builder.Property(signal => signal.Status).IsRequired();
        builder.Property(signal => signal.CreatedAtUtc).IsRequired();
        builder.Property(signal => signal.UpdatedAtUtc).IsRequired();
        builder.HasIndex(signal => new { signal.Kind, signal.Subject }).IsUnique();
        builder.HasIndex(signal => signal.Status);
    }
}
