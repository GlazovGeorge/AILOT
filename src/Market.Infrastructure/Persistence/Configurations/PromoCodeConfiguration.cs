using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode>
{
    public void Configure(EntityTypeBuilder<PromoCode> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(PromoCode.MaxCodeLength).IsRequired();
        builder.HasIndex(x => new { x.SellerId, x.Code }).IsUnique();
        builder.HasIndex(x => x.Code);

        builder.Property(x => x.FromUtc).IsRequired();
        builder.Property(x => x.ToUtc).IsRequired();
        builder.Property(x => x.DiscountType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Value).IsRequired();
        builder.Property(x => x.MaxUses).IsRequired();
        builder.Property(x => x.Uses).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.Comment).HasMaxLength(PromoCode.MaxCommentLength).IsRequired().HasDefaultValue(string.Empty);

        builder.HasOne<Seller>().WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
