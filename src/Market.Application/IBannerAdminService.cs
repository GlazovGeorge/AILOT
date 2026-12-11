namespace Market.Application;

/// <summary>
/// Ведение баннеров главной страницы консолью владельца — создание, правка, включение/выключение,
/// порядок. Изображение — через <c>Market.Infrastructure.Catalog.ImageProcessor</c>, тем же
/// обработчиком, что фотографии товара. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IBannerAdminService
{
    /// <summary>Все баннеры (включая выключенные и вне срока), по порядку показа.</summary>
    Task<IReadOnlyList<BannerAdminItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Один баннер для карточки редактирования, либо <c>null</c>, если не найден.</summary>
    Task<BannerAdminItem?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Создаёт баннер — изображение обязательно.</summary>
    Task<BannerOperationResult> CreateAsync(
        BannerInput input, byte[] imageContent, string imageFileName, string imagesRoot, string actingUserId,
        string actingUserName, CancellationToken cancellationToken);

    /// <summary>Правит баннер. <paramref name="imageContent"/> — <c>null</c>, если изображение не меняют.</summary>
    Task<BannerOperationResult> UpdateAsync(
        int id, BannerInput input, byte[]? imageContent, string imageFileName, string imagesRoot,
        string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Включает баннер.</summary>
    Task<BannerOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Выключает баннер.</summary>
    Task<BannerOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок с предыдущим по порядку баннером.</summary>
    Task<BannerOperationResult> MoveUpAsync(int id, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок со следующим по порядку баннером.</summary>
    Task<BannerOperationResult> MoveDownAsync(int id, CancellationToken cancellationToken);
}

/// <summary>
/// Поля формы баннера. <see cref="LinkUrl"/> — пусто (без ссылки), внешний адрес (только
/// http/https, <see cref="IsExternal"/> = <c>true</c>) или внутренний путь площадки
/// (<c>/category/…</c>, <c>/seller/…</c>, <c>/page/…</c>) — консоль строит его из выбора
/// категории/продавца/страницы, свободный ввод пути не допускается.
/// </summary>
public sealed record BannerInput(
    string Title, string Subtitle, string Alt, string LinkUrl, bool IsExternal,
    DateTime? ShowFromUtc, DateTime? ShowToUtc);

/// <summary>Строка списка/карточка баннера консоли.</summary>
public sealed record BannerAdminItem(
    int Id, string Title, string Subtitle, string ImagePath, string Alt, string LinkUrl, bool IsExternal,
    DateTime? ShowFromUtc, DateTime? ShowToUtc, bool IsVisible, int Order);

/// <summary>Результат операции. <see cref="Errors"/> — понятные пользователю сообщения.</summary>
public sealed record BannerOperationResult(bool Succeeded, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public static BannerOperationResult Success() => new(true, []);

    public static BannerOperationResult CreatedResult(int id) => new(true, [], id);

    public static BannerOperationResult Failure(string error) => new(false, [error]);

    public static BannerOperationResult Failure(IReadOnlyList<string> errors) => new(false, errors);
}
