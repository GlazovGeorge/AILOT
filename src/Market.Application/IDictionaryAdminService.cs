namespace Market.Application;

/// <summary>
/// Ведение словарей консолью владельца — список словарей и значения внутри каждого
/// (характеристики товаров и т.п. — продавец выбирает из активных значений, не вводит текст сам).
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IDictionaryAdminService
{
    /// <summary>Все словари для списка консоли.</summary>
    Task<IReadOnlyList<DictionarySummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Один словарь с его значениями. <c>null</c>, если не найден.</summary>
    Task<DictionaryDetails?> GetAsync(int dictionaryId, CancellationToken cancellationToken);

    /// <summary>Добавляет значение в конец списка.</summary>
    Task<DictionaryOperationResult> AddValueAsync(
        int dictionaryId, string value, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Переименовывает значение.</summary>
    Task<DictionaryOperationResult> RenameValueAsync(
        int dictionaryId, int valueId, string value, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Делает значение доступным для выбора продавцом.</summary>
    Task<DictionaryOperationResult> ActivateValueAsync(
        int dictionaryId, int valueId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Убирает значение из списка выбора — у уже выбравших его товаров ничего не меняется.</summary>
    Task<DictionaryOperationResult> DeactivateValueAsync(
        int dictionaryId, int valueId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок с предыдущим по порядку значением.</summary>
    Task<DictionaryOperationResult> MoveValueUpAsync(int dictionaryId, int valueId, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок со следующим по порядку значением.</summary>
    Task<DictionaryOperationResult> MoveValueDownAsync(int dictionaryId, int valueId, CancellationToken cancellationToken);

    /// <summary>Удаляет значение. Отклоняется, если хотя бы один параметр товара на него ссылается.</summary>
    Task<DictionaryOperationResult> DeleteValueAsync(
        int dictionaryId, int valueId, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Строка списка словарей.</summary>
public sealed record DictionarySummary(int Id, string Key, string Name, int ValueCount);

/// <summary>Словарь с его значениями для карточки.</summary>
public sealed record DictionaryDetails(int Id, string Key, string Name, IReadOnlyList<DictionaryValueItem> Values);

/// <summary>
/// Одно значение словаря в списке. <see cref="UsageCount"/> — число параметров товаров,
/// ссылающихся на него; больше нуля запрещает удаление.
/// </summary>
public sealed record DictionaryValueItem(int Id, string Value, int Order, bool IsActive, int UsageCount);

/// <summary>Результат операции над словарём/значением. <see cref="Errors"/> — сообщения для пользователя.</summary>
public sealed record DictionaryOperationResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static DictionaryOperationResult Success() => new(true, []);

    public static DictionaryOperationResult Failure(string error) => new(false, [error]);
}
