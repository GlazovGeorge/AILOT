namespace Market.Application;

/// <summary>
/// Ведение категорий консолью владельца: создание, переименование, смена адреса, порядок показа,
/// деактивация. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface ICategoryAdminService
{
    /// <summary>Все категории (включая неактивные) с числом товаров, для списка консоли.</summary>
    Task<IReadOnlyList<CategoryAdminItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Одна категория для карточки редактирования, либо <c>null</c>, если не найдена.</summary>
    Task<CategoryAdminItem?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт категорию. Пустой <paramref name="slug"/> — адрес вырабатывается из названия.
    /// <paramref name="parentId"/> — <c>null</c> для корня дерева. Успех несёт идентификатор
    /// созданной записи (<see cref="CategoryOperationResult.CreatedId"/>) — карточка «Сохранить»
    /// (в отличие от «Сохранить и закрыть») остаётся на созданной записи.
    /// </summary>
    Task<CategoryOperationResult> CreateAsync(
        string name, string slug, int displayOrder, int? parentId, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>
    /// Переименовывает категорию, меняет порядок показа, родителя и (если отличается) адрес.
    /// Родитель из поддерева самой категории (включая её саму) отклоняется как цикл —
    /// <see cref="CategoryOperationResult.Failure"/>, не исключение.
    /// <paramref name="rowVersion"/> — токен параллельного редактирования, снятый при открытии
    /// карточки: если запись изменена другим пользователем с тех пор, обновление отклоняется
    /// (<see cref="CategoryOperationResult.Conflict"/>), а не перезаписывает её молча.
    /// </summary>
    Task<CategoryOperationResult> UpdateAsync(
        int id, string name, string slug, int displayOrder, int? parentId, uint rowVersion,
        string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Сохраняет SEO-поля категории — с тем же токеном параллельного редактирования, что <see cref="UpdateAsync"/>.</summary>
    Task<CategoryOperationResult> UpdateSeoAsync(
        int id, SeoInput seo, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Скрывает категорию из навигации витрины.</summary>
    Task<CategoryOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Возвращает категорию в навигацию витрины.</summary>
    Task<CategoryOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Удаляет категорию. Отклоняется, если в ней есть хотя бы один товар.</summary>
    Task<CategoryOperationResult> DeleteAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа с предыдущим по порядку братом (тем же родителем).</summary>
    Task<CategoryOperationResult> MoveUpAsync(int id, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа со следующим по порядку братом (тем же родителем).</summary>
    Task<CategoryOperationResult> MoveDownAsync(int id, CancellationToken cancellationToken);
}

/// <summary>
/// Строка списка категорий консоли. <see cref="RowVersion"/> — токен параллельного редактирования
/// (значение системного столбца PostgreSQL <c>xmin</c> на момент чтения), несётся формой карточки
/// и возвращается в <see cref="ICategoryAdminService.UpdateAsync"/>. <see cref="ParentId"/> — <c>null</c>
/// для категорий верхнего уровня; экран строит дерево из плоского списка сам, по этому полю.
/// <see cref="SellerCount"/> — продавцы с активными товарами в категории, как в формуле <c>title</c> витрины.
/// </summary>
public sealed record CategoryAdminItem(
    int Id, string Slug, string Name, int DisplayOrder, bool IsActive, int ProductCount, uint RowVersion,
    int? ParentId, int SellerCount, string SeoTitle, string SeoH1, string SeoDescription);

/// <summary>
/// Результат операции над категорией. <see cref="Errors"/> — понятные пользователю сообщения
/// (занятый адрес, категория с товарами и т.п.), не текст исключения. <see cref="Conflict"/> —
/// отдельно от прочих ошибок: запись изменена другим пользователем между открытием формы
/// и сохранением, ввод не потерян, повторное сохранение — осознанное действие пользователя.
/// </summary>
public sealed record CategoryOperationResult(
    bool Succeeded, IReadOnlyList<string> Errors, bool Conflict = false, int? CreatedId = null)
{
    public static CategoryOperationResult Success() => new(true, []);

    public static CategoryOperationResult CreatedResult(int id) => new(true, [], CreatedId: id);

    public static CategoryOperationResult Failure(string error) => new(false, [error]);

    public static CategoryOperationResult ConflictResult() =>
        new(false, ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."], Conflict: true);
}
