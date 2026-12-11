namespace Market.Infrastructure.Email;

/// <summary>
/// Настройки SMTP. Раздел конфигурации <c>Email</c>. В репозитории значений нет: в разработке —
/// user-secrets, на сервере — переменные окружения. Без <see cref="Host"/> регистрируется
/// журналирующая заглушка — она же используется в разработке и на приёмке.
/// </summary>
public sealed class EmailOptions
{
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    /// <summary>TLS через <c>STARTTLS</c> на обычном порте — так работает большинство почтовых провайдеров.</summary>
    public bool EnableSsl { get; set; } = true;

    public string? Username { get; set; }

    public string? Password { get; set; }

    /// <summary>Адрес отправителя, виден получателю.</summary>
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>Имя отправителя, виден получателю.</summary>
    public string FromName { get; set; } = string.Empty;

    /// <summary>Сколько ждать ответ сервера, прежде чем считать отправку неудачной.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}
