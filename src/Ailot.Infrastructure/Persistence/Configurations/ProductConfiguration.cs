using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Slug)
            .HasConversion(slug => slug.Value, value => Slug.Create(value))
            .HasMaxLength(200)
            .IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();

        builder.Property(x => x.Name).HasMaxLength(300).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.Sku).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ShortDescription).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.DescriptionHtml).IsRequired();
        builder.Property(x => x.Availability)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(AvailabilityMode.InStock);
        builder.Property(x => x.LeadTimeDays);
        builder.Property(x => x.HiddenByOwner).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.HiddenReason).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Manufacturer).HasMaxLength(Product.MaxManufacturerLength).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Industry).HasMaxLength(Product.MaxIndustryLength).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Stack).HasMaxLength(Product.MaxStackLength).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Maturity).HasMaxLength(Product.MaxMaturityLength).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Limitations).HasMaxLength(Product.MaxLimitationsLength).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.VerifiedByOwner).IsRequired().HasDefaultValue(false);
        builder.OwnsOne(x => x.Seo, seo => seo.ConfigureSeo());

        builder.UseXminConcurrencyToken();

        builder.HasOne(x => x.Seller)
            .WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasIndex(x => x.SellerId);

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasIndex(x => x.CategoryId);

        builder.HasMany(x => x.Variants)
            .WithOne(x => x.Product)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Images)
            .WithOne(x => x.Product)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Parameters)
            .WithOne(x => x.Product)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Documents)
            .WithOne(x => x.Product)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation(nameof(Product.Variants))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Metadata.FindNavigation(nameof(Product.Images))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Metadata.FindNavigation(nameof(Product.Parameters))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Metadata.FindNavigation(nameof(Product.Documents))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
