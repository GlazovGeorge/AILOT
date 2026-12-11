using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class SellerConfiguration : IEntityTypeConfiguration<Seller>
{
    public void Configure(EntityTypeBuilder<Seller> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Slug)
            .HasConversion(slug => slug.Value, value => Slug.Create(value))
            .HasMaxLength(200)
            .IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.Description).IsRequired();
        builder.Property(x => x.PaymentTerms).IsRequired();
        builder.Property(x => x.DeliveryTerms).IsRequired();

        builder.Property(x => x.State)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.HasIndex(x => x.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL");

        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.HasIndex(x => x.TelegramChatId).IsUnique().HasFilter("\"TelegramChatId\" IS NOT NULL");
        builder.Property(x => x.TelegramLinkCode).HasMaxLength(64);
        builder.HasIndex(x => x.TelegramLinkCode).IsUnique().HasFilter("\"TelegramLinkCode\" IS NOT NULL");

        builder.Property(x => x.LogoPath).HasMaxLength(300);

        builder.HasOne<ReferralProgram>().WithMany()
            .HasForeignKey(x => x.ReferralProgramId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.UseXminConcurrencyToken();
    }
}
