namespace Market.Web.Reviews;

/// <summary>
/// Ответ <c>GET /reviews/state</c> — карточка товара кэшируется по адресу, не по посетителю,
/// поэтому роль и «уже оставил отзыв» узнаются отдельным (некэшируемым) запросом с клиента.
/// </summary>
public sealed record ReviewStateResponse(bool CanReview, bool AlreadyReviewed);
