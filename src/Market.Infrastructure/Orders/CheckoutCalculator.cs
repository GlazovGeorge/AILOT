using Market.Application;

namespace Market.Infrastructure.Orders;

/// <summary>
/// Сверка состава оформления с пересчитанной по БД сводкой и расщепление доступных строк
/// по продавцам — чистая логика без обращения к БД, тем же приёмом, что
/// <see cref="Catalog.CartLineCalculator"/>, поэтому проверяется юнит-тестом напрямую.
/// </summary>
public static class CheckoutCalculator
{
    /// <summary>
    /// Сравнивает то, что было отправлено на оформление, с текущей сводкой из БД
    /// (<see cref="ICartPricingService"/> — тот же механизм, что и у корзины). Любая строка,
    /// пропавшая из каталога целиком или ставшая недоступной, отклоняет оформление целиком —
    /// молча оформить по новой цене нельзя: цена в запросе не участвует вовсе, поэтому
    /// «изменилось» здесь означает «стало недоступно», а не «стоит иначе», — доступная позиция
    /// всегда оформляется по своей текущей, верной цене.
    /// </summary>
    public static CheckoutReconciliation Reconcile(IReadOnlyList<CartLineRequest> requested, CartSummary summary)
    {
        var byKey = summary.Lines.ToDictionary(l => (l.ProductId, l.VariantId));
        var messages = new List<string>();

        foreach (var request in requested)
        {
            if (!byKey.TryGetValue((request.ProductId, request.VariantId), out var line))
            {
                messages.Add("Один из товаров пропал из каталога и был бы исключён из заказа.");
                continue;
            }

            if (!line.Available)
            {
                messages.Add($"«{line.ProductName}» — {line.Reason}");
            }
        }

        var canPlace = messages.Count == 0 && requested.Count > 0 && summary.Lines.Any(l => l.Available);
        return new CheckoutReconciliation(canPlace, messages, summary.AvailableTotalKopecks);
    }

    /// <summary>Доступные строки сводки, сгруппированные по продавцу — по одному заказу на группу.</summary>
    public static IReadOnlyList<IGrouping<int, CartLine>> GroupBySeller(CartSummary summary) =>
        summary.Lines.Where(l => l.Available).GroupBy(l => l.SellerId).ToList();
}

/// <summary>
/// Результат сверки: можно ли оформлять (<see cref="CanPlace"/>), человекочитаемые причины отказа
/// и заново посчитанная сумма доступных строк — то, что показывается на форме при отказе.
/// </summary>
public sealed record CheckoutReconciliation(bool CanPlace, IReadOnlyList<string> Messages, long AvailableTotalKopecks);
