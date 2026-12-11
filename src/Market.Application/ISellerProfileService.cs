namespace Market.Application;

/// <summary>
/// Профиль продавца в кабинете: имя на витрине, описание, условия оплаты и доставки — только
/// своего продавца. Slug не входит: адрес страницы продавец не меняет. Реализация —
/// в <c>Market.Infrastructure</c>.
/// </summary>
public interface ISellerProfileService
{
    /// <summary>Профиль текущего продавца. <c>null</c>, если у учётной записи нет продавца.</summary>
    Task<SellerProfile?> GetAsync(string sellerUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Сохраняет профиль. Slug не трогает. <paramref name="rowVersion"/> — токен параллельного
    /// редактирования, снятый при открытии формы: если запись изменена другим пользователем
    /// с тех пор, обновление отклоняется (<see cref="SellerProfileOutcome.Conflict"/>), а не
    /// перезаписывает её молча.
    /// </summary>
    Task<SellerProfileOperationResult> UpdateAsync(
        string sellerUserId, SellerProfileInput input, uint rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Обрабатывает и сохраняет логотип — заменяет прежний файл, если он был.
    /// <paramref name="imagesRoot"/> — тот же корень каталога изображений, что у фото товара.
    /// </summary>
    Task<SellerProfileOperationResult> UploadLogoAsync(
        string sellerUserId, byte[] content, string imagesRoot, CancellationToken cancellationToken);

    /// <summary>Снимает логотип и удаляет файл с диска.</summary>
    Task<SellerProfileOperationResult> RemoveLogoAsync(
        string sellerUserId, string imagesRoot, CancellationToken cancellationToken);
}

/// <summary>
/// Профиль продавца для формы кабинета. <see cref="RowVersion"/> — токен параллельного
/// редактирования (значение системного столбца PostgreSQL <c>xmin</c> на момент чтения), несётся
/// формой и возвращается в <see cref="ISellerProfileService.UpdateAsync"/>.
/// </summary>
public sealed record SellerProfile(
    string Slug, string Name, string Description, string PaymentTerms, string DeliveryTerms, uint RowVersion,
    string? LogoPath = null);

/// <summary>Поля формы профиля.</summary>
public sealed record SellerProfileInput(string Name, string Description, string PaymentTerms, string DeliveryTerms);

/// <summary>Итог сохранения профиля.</summary>
public enum SellerProfileOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятные пользователю сообщения, не текст исключения.
/// <see cref="SellerProfileOutcome.Conflict"/> — отдельно от прочих ошибок: запись изменена другим
/// пользователем между открытием формы и сохранением, ввод не потерян.
/// </summary>
public sealed record SellerProfileOperationResult(SellerProfileOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static SellerProfileOperationResult Success() => new(SellerProfileOutcome.Success, []);

    public static SellerProfileOperationResult NotFound() => new(SellerProfileOutcome.NotFound, []);

    public static SellerProfileOperationResult Failure(string error) =>
        new(SellerProfileOutcome.ValidationFailed, [error]);

    public static SellerProfileOperationResult ConflictResult() =>
        new(SellerProfileOutcome.Conflict, ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
