namespace Market.Application;

/// <summary>
/// Показатели главной страницы кабинета продавца (ТЗ п. 41) — сводка вместо голого списка
/// ссылок. Реализация — в <c>Market.Infrastructure</c>, числами из БД, не подсчётом в памяти.
/// </summary>
public interface ISellerDashboardQueries
{
    /// <summary><c>null</c>, если у учётной записи нет продавца.</summary>
    Task<SellerDashboard?> GetAsync(string sellerUserId, CancellationToken cancellationToken);
}

/// <summary>
/// Показатели кабинета. <see cref="PendingReviews"/> — отзывы на товарах продавца, ещё не
/// прошедшие модерацию владельцем (ждут решения, не «ждут ответа продавца» — у отзыва в этой
/// системе нет понятия ответа продавца, только отзыв и модерация).
/// </summary>
public sealed record SellerDashboard(
    int NewOrders, int AcceptedOrders, int ActiveProducts, int HiddenByOwnerProducts,
    int PendingReviews, int ProductsWithoutPhoto);
