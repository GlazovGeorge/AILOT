using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="PaymentReceipt"/>.</summary>
public sealed class PaymentReceiptConfiguration : IEntityTypeConfiguration<PaymentReceipt>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PaymentReceipt> builder)
    {
        builder.ToTable("PaymentReceipts");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Number).HasMaxLength(PaymentReceipt.NumberMaxLength).IsRequired();
        builder.Property(r => r.FiscalData).HasMaxLength(PaymentReceipt.FiscalDataMaxLength).IsRequired();
        builder.Property(r => r.AmountKopecks).IsRequired();
        builder.Property(r => r.Method).IsRequired();
        builder.Property(r => r.RegisteredAtUtc).IsRequired();
        builder.HasIndex(r => r.PilotId);
        builder.HasIndex(r => r.Number).IsUnique();
        builder.HasOne<Escrow>()
            .WithMany()
            .HasForeignKey(r => r.EscrowId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
