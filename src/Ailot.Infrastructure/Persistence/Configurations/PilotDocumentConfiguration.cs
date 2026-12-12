using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="PilotDocument"/>.</summary>
public sealed class PilotDocumentConfiguration : IEntityTypeConfiguration<PilotDocument>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PilotDocument> builder)
    {
        builder.ToTable("PilotDocuments");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Number).HasMaxLength(PilotDocument.NumberMaxLength).IsRequired();
        builder.Property(d => d.Content).HasMaxLength(PilotDocument.ContentMaxLength);
        builder.Property(d => d.CustomerSignatureCertificate).HasMaxLength(PilotDocument.CertificateMaxLength);
        builder.Property(d => d.ExecutorSignatureCertificate).HasMaxLength(PilotDocument.CertificateMaxLength);
        builder.Property(d => d.AmountKopecks).IsRequired();
        builder.Property(d => d.Kind).IsRequired();
        builder.Property(d => d.Status).IsRequired();
        builder.Property(d => d.Version).IsRequired();
        builder.Property(d => d.EdoStatus).IsRequired();
        builder.Property(d => d.CreatedAtUtc).IsRequired();
        builder.Property(d => d.UpdatedAtUtc).IsRequired();
        builder.HasIndex(d => d.PilotId);
        builder.HasIndex(d => new { d.Kind, d.Number, d.Version }).IsUnique();
    }
}
