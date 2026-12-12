using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="RegistryRecord"/>.</summary>
public sealed class RegistryRecordConfiguration : IEntityTypeConfiguration<RegistryRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RegistryRecord> builder)
    {
        builder.ToTable("RegistryRecords");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.SubjectKind).IsRequired();
        builder.Property(record => record.SubjectName).HasMaxLength(RegistryRecord.SubjectNameMaxLength).IsRequired();
        builder.Property(record => record.Reason).HasMaxLength(RegistryRecord.ReasonMaxLength).IsRequired();
        builder.Property(record => record.Response).HasMaxLength(RegistryRecord.ResponseMaxLength);
        builder.Property(record => record.RemovalReason).HasMaxLength(RegistryRecord.RemovalReasonMaxLength);
        builder.Property(record => record.Status).IsRequired();
        builder.Property(record => record.PublishedAtUtc).IsRequired();
        builder.Property(record => record.RemovalEligibleAtUtc).IsRequired();
        builder.Property(record => record.UpdatedAtUtc).IsRequired();
        builder.HasIndex(record => record.Status);
    }
}
