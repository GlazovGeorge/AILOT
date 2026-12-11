namespace Market.Application;

/// <summary>
/// Пересчитывает строки корзины из БД по идентификаторам и количествам, присланным браузером —
/// имя, цена, наличие и продавец всегда берутся из БД, никогда из тела запроса.
/// </summary>
public interface ICartPricingService
{
    /// <summary>
    /// Строка с товаром, которого нет в БД, в ответ не попадает — показать для неё нечего.
    /// Остальные недоступные позиции остаются строкой с причиной (см. <see cref="CartLine"/>).
    /// </summary>
    Task<CartSummary> CalculateAsync(IReadOnlyList<CartLineRequest> lines, CancellationToken cancellationToken);
}
