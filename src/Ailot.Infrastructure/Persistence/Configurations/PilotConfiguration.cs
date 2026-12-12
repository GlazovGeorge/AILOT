using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class PilotConfiguration : IEntityTypeConfiguration<Pilot>
{
    public void Configure(EntityTypeBuilder<Pilot> builder)
    {
        builder.ToTable("Pilots");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(Pilot.TitleMaxLength)
            .IsRequired();
        builder.Property(x => x.Kpi)
            .HasMaxLength(Pilot.KpiMaxLength)
            .IsRequired();
        builder.Property(x => x.ExecutorUserId)
            .HasMaxLength(450)
            .IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.Property(x => x.WarrantyDays).IsRequired();
        builder.Property(x => x.WarrantyEndsAtUtc);
        builder.Property(x => x.WarrantyClaimedAtUtc);
        builder.Property(x => x.KpiFactValue).HasPrecision(18, 2);
        builder.Property(x => x.KpiThresholdValue).HasPrecision(18, 2);
        builder.Property(x => x.KpiThresholdDirection).IsRequired();
        builder.Property(x => x.KpiFactSource).IsRequired();
        builder.Property(x => x.KpiFactImportedAtUtc);
        builder.Property(x => x.KpiAcceptedByDataAtUtc);
        builder.Property(x => x.PlaybookCode).HasMaxLength(Pilot.PlaybookCodeMaxLength);
        builder.Property(x => x.PlaybookAppliedAtUtc);
        builder.Property(x => x.SyntheticDatasetCode).HasMaxLength(Pilot.SyntheticDatasetCodeMaxLength);

        // The cabinet lists pilots by executor and state; the card address is the identifier.
        builder.HasIndex(x => new { x.ExecutorUserId, x.Status });

        // Клиентская запись заказчика: удаление клиента снимает связь (SET NULL), пилот остаётся.
        // Снимка имени у пилота нет — заказчик виден только через эту связь.
        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.CustomerId);

        builder.UseXminConcurrencyToken();
    }
}
