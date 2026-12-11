using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Number).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Number).IsUnique();

        builder.Property(x => x.CheckoutReference).IsRequired();
        builder.HasIndex(x => x.CheckoutReference);

        builder.HasOne<Seller>().WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasIndex(x => x.SellerId);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.HasIndex(x => x.Status);

        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.ConsentAcceptedAtUtc).IsRequired();
        builder.Property(x => x.TotalKopecks).IsRequired();

        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.CustomerId);

        // Снимок слова живёт в заказе отдельно от ссылки: удаление кода продавцом не стирает,
        // чем покупатель заплатил меньше.
        builder.HasOne<PromoCode>().WithMany()
            .HasForeignKey(x => x.PromoCodeId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Property(x => x.PromoCode).HasMaxLength(Domain.PromoCode.MaxCodeLength).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.PromoDiscountKopecks).IsRequired().HasDefaultValue(0L);

        builder.OwnsOne(x => x.Contact, contact =>
        {
            contact.Property(c => c.Name).HasColumnName("ContactName").HasMaxLength(200).IsRequired();
            contact.Property(c => c.Phone).HasColumnName("ContactPhone").HasMaxLength(50).IsRequired();
            contact.Property(c => c.Email).HasColumnName("ContactEmail").HasMaxLength(200).IsRequired();
            contact.Property(c => c.Comment).HasColumnName("ContactComment").IsRequired();
        });
        builder.Navigation(x => x.Contact).IsRequired();

        builder.HasMany(x => x.Lines)
            .WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Metadata.FindNavigation(nameof(Order.Lines))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.StatusHistory)
            .WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Metadata.FindNavigation(nameof(Order.StatusHistory))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
