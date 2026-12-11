using Market.Domain;

namespace Market.Application;

/// <summary>
/// Чтение информационных страниц для витрины: только активные. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IInfoPageQueries
{
    /// <summary>Активная страница по slug, либо <c>null</c>, если такой нет или она неактивна.</summary>
    Task<InfoPage?> GetActiveAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Активные страницы для навигации подвала, по названию — только готовое, черновики сюда не попадают.</summary>
    Task<IReadOnlyList<InfoPageNavItem>> GetActiveNavItemsAsync(CancellationToken cancellationToken);
}

/// <summary>Одна ссылка подвала витрины.</summary>
public sealed record InfoPageNavItem(string Slug, string Title);
