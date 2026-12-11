using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

/// <summary>
/// Одинаковая раскладка owned-типа <see cref="SeoFields"/> на всех сущностях, которые его несут:
/// три колонки <c>SeoTitle</c>/<c>SeoH1</c>/<c>SeoDescription</c>, пустая строка вместо NULL.
/// </summary>
internal static class SeoFieldsConfiguration
{
    public static void ConfigureSeo<TOwner>(this OwnedNavigationBuilder<TOwner, SeoFields> builder)
        where TOwner : class
    {
        builder.Property(x => x.Title).HasColumnName("SeoTitle").HasMaxLength(SeoFields.MaxTitleLength)
            .IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.H1).HasColumnName("SeoH1").HasMaxLength(SeoFields.MaxH1Length)
            .IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Description).HasColumnName("SeoDescription").HasMaxLength(SeoFields.MaxDescriptionLength)
            .IsRequired().HasDefaultValue(string.Empty);
    }
}
