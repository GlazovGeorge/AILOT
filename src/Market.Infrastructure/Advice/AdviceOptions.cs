namespace Market.Infrastructure.Advice;

/// <summary>Настройки обращения к службе подбора. Раздел конфигурации <c>Advice</c>.</summary>
public sealed class AdviceOptions
{
    /// <summary>
    /// Адрес службы подбора. Не задан — работает <see cref="StubProductAdvisor"/>; задан — вместо
    /// неё регистрируется <see cref="HttpProductAdvisor"/>. В репозитории значения нет: в разработке —
    /// user-secrets, на сервере — переменная окружения.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>Сколько ждать ответ службы, прежде чем отступить на обычный поиск.</summary>
    public int TimeoutSeconds { get; set; } = 5;

    /// <summary>
    /// Сколько обращений к службе подбора может выполняться одновременно — по всем посетителям
    /// сразу. Ответ подбора не кэшируется и стоит дорого, поэтому предел общий, а не на IP.
    /// </summary>
    public int ConcurrencyLimit { get; set; } = 3;
}
