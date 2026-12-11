namespace Market.Application;

/// <summary>
/// Несекретные настройки платформы, редактируемые владельцем в консоли. Реализация с хранением
/// в БД — работа отдельной карточки; до неё в DI стоит заглушка, читающая значения из
/// конфигурации (менять их тогда можно только правкой конфигурации на сервере).
/// </summary>
public interface ISettingsStore
{
    /// <summary>Значение настройки, либо <c>null</c>, если не задана.</summary>
    Task<string?> GetAsync(string key, CancellationToken cancellationToken);

    /// <summary>Задаёт значение настройки.</summary>
    Task SetAsync(string key, string value, string? updatedByUserId, CancellationToken cancellationToken);
}
