using Market.Domain;

namespace Market.Application;

/// <summary>
/// Чтение баннеров и подборок для главной страницы витрины — только видимое, в сроке, товары
/// только опубликованные продавцов <c>Active</c>. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IPromoQueries
{
    /// <summary>Баннеры, показанные прямо сейчас (видимость и срок), по порядку.</summary>
    Task<IReadOnlyList<Banner>> GetActiveBannersAsync(CancellationToken cancellationToken);

    /// <summary>Включённые подборки с их опубликованными товарами, по порядку.</summary>
    Task<IReadOnlyList<HomeCollection>> GetVisibleCollectionsAsync(CancellationToken cancellationToken);
}

/// <summary>Одна подборка на главной — только товары, которые сейчас видны на витрине.</summary>
public sealed record HomeCollection(int Id, string Name, IReadOnlyList<Product> Products);
