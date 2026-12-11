namespace Market.Domain;

/// <summary>
/// SEO-поля служебного маршрута витрины — страницы, у которой нет своей сущности (главная,
/// каталог, поиск, список продавцов). Список маршрутов фиксирован: запись на другой адрес
/// не создаётся.
/// </summary>
public sealed class SeoRoute
{
    /// <summary>Адреса, для которых ведутся поля — в порядке показа в консоли.</summary>
    public static readonly IReadOnlyList<string> KnownRoutes = ["/", "/catalog", "/search", "/sellers"];

    private SeoRoute()
    {
    }

    /// <exception cref="ArgumentException">Маршрут не из <see cref="KnownRoutes"/>.</exception>
    public SeoRoute(string route, SeoFields seo)
    {
        if (!KnownRoutes.Contains(route))
        {
            throw new ArgumentException($"Маршрут «{route}» не ведётся в SEO площадки.", nameof(route));
        }

        Route = route;
        Seo = seo ?? throw new ArgumentNullException(nameof(seo));
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Адрес страницы — ключ записи.</summary>
    public string Route { get; private set; } = string.Empty;

    /// <summary>Переопределения полей страницы.</summary>
    public SeoFields Seo { get; private set; } = SeoFields.Empty;

    /// <summary>Заменяет переопределения целиком.</summary>
    public void SetSeo(SeoFields seo) => Seo = seo ?? throw new ArgumentNullException(nameof(seo));
}
