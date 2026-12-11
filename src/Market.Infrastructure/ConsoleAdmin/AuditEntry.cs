namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Одна строка журнала действий консоли и кабинета — служебная сущность платформы, не предметная
/// область. <see cref="UserName"/> — снимок имени на момент действия: учётная запись могла
/// с тех пор смениться или исчезнуть, запись журнала должна остаться читаемой.
/// </summary>
public sealed class AuditEntry
{
    public int Id { get; set; }

    public string? UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string ObjectType { get; set; } = string.Empty;

    public string? ObjectId { get; set; }

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
