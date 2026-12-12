using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ExecutorVerification"/>.</summary>
public sealed class ExecutorVerificationConfiguration : IEntityTypeConfiguration<ExecutorVerification>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExecutorVerification> builder)
    {
        builder.ToTable("ExecutorVerifications");
        builder.HasKey(verification => verification.Id);
        builder.Property(verification => verification.Inn).HasMaxLength(ExecutorVerification.InnMaxLength).IsRequired();
        builder.Property(verification => verification.Ogrn).HasMaxLength(ExecutorVerification.OgrnMaxLength).IsRequired();
        builder.Property(verification => verification.OwnerName).HasMaxLength(ExecutorVerification.OwnerNameMaxLength).IsRequired();
        builder.Property(verification => verification.RejectReason).HasMaxLength(ExecutorVerification.RejectReasonMaxLength);
        builder.Property(verification => verification.Status).IsRequired();
        builder.Property(verification => verification.SubmittedAtUtc).IsRequired();
        builder.Property(verification => verification.UpdatedAtUtc).IsRequired();
        builder.HasIndex(verification => verification.SellerId).IsUnique();
    }
}
