using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

/// <summary>
/// Токен параллельного редактирования консоли и кабинета — общая настройка для всех сущностей,
/// которые он затрагивает (раздел 5.4 текстового ТЗ). Системный столбец PostgreSQL <c>xmin</c>,
/// миграции не требует — см. ловушку следующей генерируемой миграции в <c>DATABASE.md</c>.
/// </summary>
internal static class ConcurrencyTokenConfiguration
{
    public static void UseXminConcurrencyToken<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class
    {
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }
}
