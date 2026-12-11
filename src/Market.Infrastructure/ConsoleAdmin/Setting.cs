namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Одна несекретная настройка платформы, редактируемая владельцем в консоли (бренд, слоган,
/// адрес копии заказов, тексты) — служебная сущность платформы, не предметная область. Секреты
/// сюда не попадают — только env/user-secrets.
/// </summary>
public sealed class Setting
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; }

    public string? UpdatedByUserId { get; set; }
}
