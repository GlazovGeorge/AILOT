namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Роль команды консоли — служебная сущность платформы, не предметная область (в
/// <c>Market.Domain</c> не заводится). Защищённая роль («Администратор») не переименовывается
/// и не удаляется.
/// </summary>
public sealed class ConsoleRole
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsProtected { get; set; }
}

/// <summary>Один ключ права, выданный роли. Пара (роль, ключ) уникальна.</summary>
public sealed class ConsoleRolePermission
{
    public int Id { get; set; }

    public int ConsoleRoleId { get; set; }

    public string PermissionKey { get; set; } = string.Empty;
}

/// <summary>
/// Назначение роли учётной записи консоли. <see cref="UserId"/> — сам первичный ключ: у учётной
/// записи ровно одна роль консоли, Identity этой таблицей не трогается.
/// </summary>
public sealed class ConsoleRoleAssignment
{
    public string UserId { get; set; } = string.Empty;

    public int ConsoleRoleId { get; set; }
}
