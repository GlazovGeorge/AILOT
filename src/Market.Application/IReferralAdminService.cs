namespace Market.Application;

/// <summary>
/// Ведение реферальных программ консолью: список со статистикой, карточка, перевыпуск кода.
/// Вознаграждения нет — ни поля, ни расчёта.
/// </summary>
public interface IReferralAdminService
{
    /// <summary>Все программы со статистикой, новые сверху.</summary>
    Task<IReadOnlyList<ReferralProgramItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Программа со статистикой, либо <c>null</c>.</summary>
    Task<ReferralProgramItem?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Заводит программу со случайным кодом.</summary>
    Task<ReferralOperationResult> CreateAsync(
        ReferralProgramInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Меняет название, срок атрибуции, период и комментарий.</summary>
    Task<ReferralOperationResult> UpdateAsync(
        int id, ReferralProgramInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Включает программу.</summary>
    Task<ReferralOperationResult> ActivateAsync(int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Выключает программу.</summary>
    Task<ReferralOperationResult> DeactivateAsync(int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Перевыпускает код — прежние ссылки перестают работать; действие пишется в журнал.</summary>
    Task<ReferralOperationResult> ReissueCodeAsync(int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Поля программы из формы консоли.</summary>
public sealed record ReferralProgramInput(
    string Name, int AttributionDays, DateTime? FromUtc, DateTime? ToUtc, string? Comment);

/// <summary>
/// Программа со статистикой: переходы, уникальные посетители (по хешу), регистрации покупателей,
/// заявки продавцов.
/// </summary>
public sealed record ReferralProgramItem(
    int Id, string Name, string Code, bool IsActive, DateTime? FromUtc, DateTime? ToUtc, int AttributionDays,
    string Comment, int Visits, int UniqueVisitors, int BuyerRegistrations, int SellerApplications);

/// <summary>Результат операции. <see cref="Errors"/> — понятные пользователю сообщения.</summary>
public sealed record ReferralOperationResult(bool Succeeded, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public static ReferralOperationResult Success() => new(true, []);

    public static ReferralOperationResult CreatedResult(int id) => new(true, [], id);

    public static ReferralOperationResult Failure(string error) => new(false, [error]);
}
