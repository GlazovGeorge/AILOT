namespace Market.Web.Options;

/// <summary>Настройки output cache публичных страниц. Раздел конфигурации <c>Cache</c>.</summary>
public sealed class CacheOptions
{
    /// <summary>Срок жизни кэшированной страницы, минуты — страховка, а не единственная защита.</summary>
    public int PublicTtlMinutes { get; set; } = 5;
}
