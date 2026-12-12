using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="Escrow"/>.</summary>
public sealed class EscrowConfiguration : IEntityTypeConfiguration<Escrow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Escrow> builder)
    {
        builder.ToTable("Escrows");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.ClientName).HasMaxLength(Escrow.ClientNameMaxLength).IsRequired();
        builder.Property(e => e.AmountKopecks).IsRequired();
        builder.Property(e => e.Status).IsRequired();
        builder.Property(e => e.CommissionKopecks).IsRequired();
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.PaidAtUtc);
        builder.Property(e => e.MovedAtUtc);
        builder.HasIndex(e => e.Status);

        // Клиентская запись заказчика: удаление клиента снимает связь (SET NULL), текст ClientName
        // остаётся снимком регистра — эскроу не теряет строку заказчика.
        builder.HasOne(e => e.Customer)
            .WithMany()
            .HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => e.CustomerId);
    }
}
