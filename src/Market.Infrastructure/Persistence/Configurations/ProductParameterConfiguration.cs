using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class ProductParameterConfiguration : IEntityTypeConfiguration<ProductParameter>
{
    public void Configure(EntityTypeBuilder<ProductParameter> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Value).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Order).IsRequired();

        builder.UseXminConcurrencyToken();

        // Restrict — то же правило, что вариант/фотография не переживают удаление товара, но
        // здесь наоборот: характеристику (значение словаря), на которую ссылается хоть один
        // параметр товара, нельзя удалить (проверка — на уровне DictionaryAdminService).
        builder.HasOne(x => x.Characteristic)
            .WithMany()
            .HasForeignKey(x => x.CharacteristicId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.CharacteristicId);

        builder.HasIndex(x => x.ProductId);
    }
}
