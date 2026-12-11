using Market.Domain;

namespace Market.Application;

/// <summary>
/// Отзывы о товарах: витрина читает опубликованные и принимает новые от вошедшего покупателя,
/// консоль модерирует, кабинет продавца читает отзывы своих товаров. Реализация — в
/// <c>Market.Infrastructure</c>.
/// </summary>
public interface IReviewService
{
    /// <summary>Опубликованные отзывы товара, свежие сверху — для карточки товара.</summary>
    Task<IReadOnlyList<ReviewItem>> GetPublishedForProductAsync(int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Уже ли вошедший покупатель отправлял отзыв на этот товар — для формы на карточке
    /// (кэшируемая страница не знает роль запросившего, состояние подгружается отдельным запросом).
    /// </summary>
    Task<bool> HasReviewedAsync(string userId, int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Отправляет отзыв от вошедшего покупателя. Второй отзыв того же покупателя на тот же
    /// товар — <see cref="ReviewSubmissionOutcome.AlreadyReviewed"/>, не исключение.
    /// </summary>
    Task<ReviewSubmissionResult> SubmitAsync(string userId, int productId, string text, CancellationToken cancellationToken);

    /// <summary>Страница отзывов для консоли, опционально по статусу.</summary>
    Task<Paged<ReviewConsoleItem>> ListForConsoleAsync(ReviewStatus? status, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Публикует отзыв и пишет запись в <see cref="IAuditLog"/> (без текста отзыва — только id).
    /// <c>false</c>, если отзыва с таким id нет.
    /// </summary>
    Task<bool> PublishAsync(int reviewId, string moderatorUserId, string moderatorUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Скрывает отзыв и пишет запись в <see cref="IAuditLog"/> (без текста отзыва — только id).
    /// <c>false</c>, если отзыва с таким id нет.
    /// </summary>
    Task<bool> HideAsync(int reviewId, string moderatorUserId, string moderatorUserName, CancellationToken cancellationToken);

    /// <summary>Отзывы на товары продавца, любого статуса — только чтение, без права модерации.</summary>
    Task<Paged<ReviewConsoleItem>> ListForSellerAsync(string sellerUserId, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Псевдонимизирует все отзывы клиента при удалении его клиентской записи — вызывается
    /// перед самим удалением, до того как исчезнет <c>CustomerId</c>, на который они ссылаются.
    /// </summary>
    Task AnonymizeForCustomerAsync(int customerId, CancellationToken cancellationToken);
}

/// <summary>Один отзыв на витрине.</summary>
public sealed record ReviewItem(string AuthorName, string Text, DateTime CreatedAtUtc);

/// <summary>Строка списка отзывов консоли/кабинета продавца.</summary>
public sealed record ReviewConsoleItem(
    int Id, int ProductId, string ProductName, string AuthorName, string Text, ReviewStatus Status,
    DateTime CreatedAtUtc, DateTime? ModeratedAtUtc, string? ModeratedByUserName);

/// <summary>Итог отправки отзыва.</summary>
public enum ReviewSubmissionOutcome
{
    Success,
    AlreadyReviewed,
    NotACustomer,
    InvalidText,
}

/// <summary>Результат отправки. <see cref="Errors"/> — понятное пользователю сообщение.</summary>
public sealed record ReviewSubmissionResult(ReviewSubmissionOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ReviewSubmissionResult Success() => new(ReviewSubmissionOutcome.Success, []);

    public static ReviewSubmissionResult Failure(ReviewSubmissionOutcome outcome, string error) =>
        new(outcome, [error]);
}
