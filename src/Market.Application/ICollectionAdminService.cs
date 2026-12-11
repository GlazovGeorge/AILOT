namespace Market.Application;

/// <summary>
/// Ведение подборок товаров консолью владельца — список, карточка, товары внутри. Реализация —
/// в <c>Market.Infrastructure</c>.
/// </summary>
public interface ICollectionAdminService
{
    /// <summary>Все подборки (включая выключенные), по порядку показа.</summary>
    Task<IReadOnlyList<CollectionAdminItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Одна подборка с её товарами, либо <c>null</c>, если не найдена.</summary>
    Task<CollectionDetails?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Создаёт подборку. Успех несёт идентификатор — карточка «Сохранить» остаётся на созданной записи.</summary>
    Task<CollectionOperationResult> CreateAsync(
        string name, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Переименовывает подборку.</summary>
    Task<CollectionOperationResult> RenameAsync(
        int id, string name, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Включает подборку.</summary>
    Task<CollectionOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Выключает подборку.</summary>
    Task<CollectionOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок с предыдущей по порядку подборкой.</summary>
    Task<CollectionOperationResult> MoveUpAsync(int id, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок со следующей по порядку подборкой.</summary>
    Task<CollectionOperationResult> MoveDownAsync(int id, CancellationToken cancellationToken);

    /// <summary>Добавляет товар в подборку. Повтор товара — понятная ошибка формы.</summary>
    Task<CollectionOperationResult> AddProductAsync(
        int id, int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Убирает товар из подборки.</summary>
    Task<CollectionOperationResult> RemoveProductAsync(
        int id, int collectionProductId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок товара в подборке с предыдущим по порядку.</summary>
    Task<CollectionOperationResult> MoveProductUpAsync(int id, int collectionProductId, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок товара в подборке со следующим по порядку.</summary>
    Task<CollectionOperationResult> MoveProductDownAsync(int id, int collectionProductId, CancellationToken cancellationToken);
}

/// <summary>Строка списка подборок консоли.</summary>
public sealed record CollectionAdminItem(int Id, string Name, int Order, bool IsVisible, int ProductCount);

/// <summary>Подборка с её товарами для карточки.</summary>
public sealed record CollectionDetails(int Id, string Name, int Order, bool IsVisible, IReadOnlyList<CollectionProductItem> Products);

/// <summary>Один товар в подборке консоли.</summary>
public sealed record CollectionProductItem(int Id, int ProductId, string ProductName, string SellerName, int Order);

/// <summary>Результат операции. <see cref="Errors"/> — понятные пользователю сообщения.</summary>
public sealed record CollectionOperationResult(bool Succeeded, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public static CollectionOperationResult Success() => new(true, []);

    public static CollectionOperationResult CreatedResult(int id) => new(true, [], id);

    public static CollectionOperationResult Failure(string error) => new(false, [error]);
}
