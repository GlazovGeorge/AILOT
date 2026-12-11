using Market.Domain;

namespace Market.Application;

/// <summary>
/// «SEO площадки» консоли — ручные поля страниц без своей сущности (<see cref="SeoRoute.KnownRoutes"/>).
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface ISeoRouteAdminService
{
    /// <summary>Все ведущиеся маршруты в фиксированном порядке — без записи в БД поля пустые.</summary>
    Task<IReadOnlyList<SeoRouteAdminItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Сохраняет поля маршрута (создаёт запись при первом сохранении).</summary>
    Task<SeoRouteOperationResult> UpdateAsync(
        string route, SeoInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Чтение полей маршрута витриной.</summary>
public interface ISeoRouteQueries
{
    /// <summary>Поля маршрута; <see cref="SeoFields.Empty"/>, если записи нет.</summary>
    Task<SeoFields> GetAsync(string route, CancellationToken cancellationToken);
}

/// <summary>Одна строка «SEO площадки».</summary>
public sealed record SeoRouteAdminItem(string Route, string Title, string H1, string Description);

/// <summary>Результат сохранения; <see cref="Errors"/> — понятные пользователю сообщения.</summary>
public sealed record SeoRouteOperationResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static SeoRouteOperationResult Success() => new(true, []);

    public static SeoRouteOperationResult Failure(string error) => new(false, [error]);
}
