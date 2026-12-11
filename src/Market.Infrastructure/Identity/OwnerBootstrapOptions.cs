namespace Market.Infrastructure.Identity;

/// <summary>
/// Данные для создания единственной учётной записи владельца при первом старте. Раздел
/// конфигурации <c>OwnerBootstrap</c>. В репозитории значений нет: в разработке — user-secrets,
/// на сервере — переменные окружения. Без обоих полей учётная запись владельца не создаётся,
/// а не падает приложение.
/// </summary>
public sealed class OwnerBootstrapOptions
{
    /// <summary>Почта владельца — она же логин.</summary>
    public string? Email { get; set; }

    /// <summary>Первичный пароль. Владелец меняет его после первого входа (страница смены пароля).</summary>
    public string? Password { get; set; }
}
