using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.NormalizedEmail).HasMaxLength(200);
        builder.HasIndex(x => x.NormalizedEmail);
        builder.Property(x => x.Phone).HasMaxLength(50);
        builder.Property(x => x.NormalizedPhone).HasMaxLength(50);
        builder.HasIndex(x => x.NormalizedPhone);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Comment).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.ConsentAtUtc);
        builder.Property(x => x.ConsentBasis).HasMaxLength(200);
        builder.Property(x => x.BlockReason).HasMaxLength(Customer.BlockReasonMaxLength);
        builder.Property(x => x.BlockedAtUtc);
        builder.Property(x => x.DocumentCheckType).HasMaxLength(Customer.DocumentCheckTypeMaxLength);
        builder.Property(x => x.DocumentCheckAtUtc);
        builder.Property(x => x.DocumentCheckByUserName).HasMaxLength(256);

        // Удаление программы (в консоли его нет) не должно уносить клиентов — отметка просто снимается.
        builder.HasOne<ReferralProgram>().WithMany()
            .HasForeignKey(x => x.ReferralProgramId)
            .OnDelete(DeleteBehavior.SetNull);

        // Тот же формат, что Id учётной записи Identity (AspNetUsers). Без FK-ограничения —
        // связь одностороняя (клиентская запись знает учётную, обратной навигации нет),
        // единственность обеспечивает частичный уникальный индекс (пока значение не NULL).
        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.HasIndex(x => x.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL");

        builder.UseXminConcurrencyToken();
    }
}

internal sealed class CustomerCompanyConfiguration : IEntityTypeConfiguration<CustomerCompany>
{
    public void Configure(EntityTypeBuilder<CustomerCompany> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.HasIndex(x => x.CustomerId);

        builder.Property(x => x.Name).HasMaxLength(300).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.Inn).HasMaxLength(12).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.UseXminConcurrencyToken();
    }
}
