using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DiscountType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Value).IsRequired();
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);

        // Restrict — тот же приём, что Product→Seller: продавцов не удаляют (только
        // блокируют), но контракт FK остаётся согласованным на случай, если появится.
        builder.HasOne<Seller>().WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.SellerId);

        builder.HasMany(x => x.Products)
            .WithOne(x => x.Promotion)
            .HasForeignKey(x => x.PromotionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation(nameof(Promotion.Products))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
