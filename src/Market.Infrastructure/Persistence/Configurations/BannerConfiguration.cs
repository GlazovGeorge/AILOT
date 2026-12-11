using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class BannerConfiguration : IEntityTypeConfiguration<Banner>
{
    public void Configure(EntityTypeBuilder<Banner> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Subtitle).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ImagePath).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Alt).HasMaxLength(200).IsRequired();
        builder.Property(x => x.LinkUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Order).IsRequired();
        builder.Property(x => x.IsVisible).IsRequired().HasDefaultValue(true);
    }
}
