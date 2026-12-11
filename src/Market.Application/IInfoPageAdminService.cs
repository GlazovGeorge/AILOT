namespace Market.Application;

/// <summary>
/// Ведение информационных страниц консолью владельца: список, создание, правка, публикация.
/// Тексты страниц — забота владельца/EDITOR, эта карточка даёт только механизм. Реализация —
/// в <c>Market.Infrastructure</c>.
/// </summary>
public interface IInfoPageAdminService
{
    /// <summary>Все страницы (включая неактивные), для списка консоли.</summary>
    Task<IReadOnlyList<InfoPageAdminItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Одна страница для карточки редактирования, либо <c>null</c>, если не найдена.</summary>
    Task<InfoPageAdminItem?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт страницу. Пустой <paramref name="slug"/> — адрес вырабатывается из заголовка.
    /// <paramref name="contentHtml"/> проходит через общий санитайзер (тот же, что кабинет
    /// продавца) — вызывающая сторона не обязана чистить его сама.
    /// </summary>
    Task<InfoPageOperationResult> CreateAsync(
        string title, string slug, string contentHtml, bool isActive, CancellationToken cancellationToken);

    /// <summary>
    /// Правит страницу. <paramref name="rowVersion"/> — токен параллельного редактирования,
    /// снятый при открытии карточки: если запись изменена другим пользователем с тех пор,
    /// обновление отклоняется (<see cref="InfoPageOperationResult.Conflict"/>), а не перезаписывает
    /// её молча.
    /// </summary>
    Task<InfoPageOperationResult> UpdateAsync(
        int id, string title, string slug, string contentHtml, bool isActive, uint rowVersion,
        CancellationToken cancellationToken);

    /// <summary>Сохраняет SEO-поля страницы — с тем же токеном параллельного редактирования, что <see cref="UpdateAsync"/>.</summary>
    Task<InfoPageOperationResult> UpdateSeoAsync(int id, SeoInput seo, uint rowVersion, CancellationToken cancellationToken);
}

/// <summary>
/// Строка списка/карточки информационных страниц консоли. <see cref="RowVersion"/> — токен
/// параллельного редактирования (значение системного столбца PostgreSQL <c>xmin</c> на момент
/// чтения), несётся формой карточки и возвращается в <see cref="IInfoPageAdminService.UpdateAsync"/>.
/// </summary>
public sealed record InfoPageAdminItem(
    int Id, string Slug, string Title, string ContentHtml, bool IsActive, DateTime UpdatedAtUtc, uint RowVersion,
    string SeoTitle, string SeoH1, string SeoDescription);

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятные пользователю сообщения (пустой заголовок,
/// занятый адрес), не текст исключения. <see cref="Conflict"/> — отдельно: запись изменена другим
/// пользователем между открытием формы и сохранением, ввод не потерян.
/// </summary>
public sealed record InfoPageOperationResult(
    bool Succeeded, IReadOnlyList<string> Errors, bool Conflict = false, int? CreatedId = null)
{
    public static InfoPageOperationResult Success() => new(true, []);

    public static InfoPageOperationResult CreatedResult(int id) => new(true, [], CreatedId: id);

    public static InfoPageOperationResult Failure(string error) => new(false, [error]);

    public static InfoPageOperationResult ConflictResult() =>
        new(false, ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."], Conflict: true);
}
