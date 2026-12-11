using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class DictionaryValueConfiguration : IEntityTypeConfiguration<DictionaryValue>
{
    public void Configure(EntityTypeBuilder<DictionaryValue> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Value).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Order).IsRequired();
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);

        builder.HasIndex(x => x.DictionaryId);
    }
}
