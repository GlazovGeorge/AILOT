using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class SeoRouteConfiguration : IEntityTypeConfiguration<SeoRoute>
{
    public void Configure(EntityTypeBuilder<SeoRoute> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Route).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.Route).IsUnique();
        builder.OwnsOne(x => x.Seo, seo => seo.ConfigureSeo());
    }
}
