namespace Market.Application;

/// <summary>
/// Вопросы покупателей о товаре: витрина читает и принимает новые (без модерации — виден сразу),
/// кабинет продавца отвечает на вопросы своих товаров, консоль удаляет. Реализация — в
/// <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductQuestionService
{
    /// <summary>Вопросы товара с ответами, свежие сверху — для карточки товара.</summary>
    Task<IReadOnlyList<ProductQuestionItem>> GetForProductAsync(int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Задаёт вопрос. <paramref name="userId"/> — вошедший покупатель (вопрос — по учётной
    /// записи, <paramref name="guestName"/>/<paramref name="guestEmail"/> не используются);
    /// <c>null</c> — гость, тогда обязательны оба гостевых поля. Виден сразу — без модерации.
    /// </summary>
    Task<ProductQuestionOperationResult> AskAsync(
        string? userId, int productId, string? guestName, string? guestEmail, string text,
        CancellationToken cancellationToken);

    /// <summary>Вопросы продавца по всем его товарам, неотвеченные первыми.</summary>
    Task<Paged<ProductQuestionSellerItem>> ListForSellerAsync(
        string sellerUserId, int page, CancellationToken cancellationToken);

    /// <summary>Отвечает на вопрос своего товара — чужой товар для продавца не отличим от несуществующего.</summary>
    Task<ProductQuestionOperationResult> AnswerAsync(
        string sellerUserId, int questionId, string answer, CancellationToken cancellationToken);

    /// <summary>Страница вопросов для консоли, свежие сверху.</summary>
    Task<Paged<ProductQuestionConsoleItem>> ListForConsoleAsync(int page, CancellationToken cancellationToken);

    /// <summary>Удаляет вопрос — пишет запись в <see cref="IAuditLog"/> (без текста — только id).</summary>
    Task<ProductQuestionOperationResult> DeleteAsync(
        int questionId, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Один вопрос на витрине.</summary>
public sealed record ProductQuestionItem(
    int Id, string AuthorName, string Text, DateTime CreatedAtUtc, string Answer, DateTime? AnsweredAtUtc);

/// <summary>Строка списка вопросов кабинета продавца.</summary>
public sealed record ProductQuestionSellerItem(
    int Id, int ProductId, string ProductName, string AuthorName, string Text, DateTime CreatedAtUtc,
    string Answer, DateTime? AnsweredAtUtc);

/// <summary>Строка списка вопросов консоли.</summary>
public sealed record ProductQuestionConsoleItem(
    int Id, int ProductId, string ProductName, string SellerName, string AuthorName, string Text,
    DateTime CreatedAtUtc, string Answer, DateTime? AnsweredAtUtc);

/// <summary>Итог операции.</summary>
public enum ProductQuestionOutcome
{
    Success,
    NotFound,
    ValidationFailed,
}

/// <summary>Результат операции. <see cref="Errors"/> — понятное пользователю сообщение.</summary>
public sealed record ProductQuestionOperationResult(ProductQuestionOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ProductQuestionOperationResult Success() => new(ProductQuestionOutcome.Success, []);

    public static ProductQuestionOperationResult NotFound() => new(ProductQuestionOutcome.NotFound, []);

    public static ProductQuestionOperationResult Failure(string error) =>
        new(ProductQuestionOutcome.ValidationFailed, [error]);
}
