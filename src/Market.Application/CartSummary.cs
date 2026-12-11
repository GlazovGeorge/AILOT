namespace Market.Application;

/// <summary>
/// Ответ единственного JSON-эндпоинта проекта, <c>POST /cart/lines</c>.
/// <see cref="TotalKopecks"/> — сумма всех строк; <see cref="AvailableTotalKopecks"/> — только
/// доступных, именно она уходит на оформление.
/// </summary>
public sealed record CartSummary(IReadOnlyList<CartLine> Lines, long TotalKopecks, long AvailableTotalKopecks);
