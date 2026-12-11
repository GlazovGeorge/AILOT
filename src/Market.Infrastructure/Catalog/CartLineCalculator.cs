using Market.Application;
using Market.Domain;

namespace Market.Infrastructure.Catalog;

/// <summary>
/// Строит строки корзины из уже загруженных товаров — без обращения к БД, поэтому проверяется
/// юнит-тестом напрямую (единственная точка входа для <see cref="CartPricingService"/>).
/// </summary>
internal static class CartLineCalculator
{
    /// <summary>Нижняя граница количества в строке.</summary>
    public const int MinQuantity = 1;

    /// <summary>Верхняя граница количества в строке.</summary>
    public const int MaxQuantity = 99;

    /// <summary>
    /// Товар, которого нет среди <paramref name="productsById"/>, не даёт строки — показать для
    /// него нечего. Количество из <paramref name="requests"/> ограничивается диапазоном
    /// <see cref="MinQuantity"/>–<see cref="MaxQuantity"/>, цена в запросе не участвует вовсе.
    /// <paramref name="promotionsByProductId"/> — акции, отобранные вызывающей стороной для
    /// каждого товара (см. <see cref="Product.PriceAt"/>); товар без записи в словаре получает
    /// цену без скидки. <paramref name="promoCodes"/> — введённые на оформлении коды (по одному
    /// на продавца); корзина их не передаёт.
    /// </summary>
    public static CartSummary Calculate(
        IReadOnlyList<CartLineRequest> requests, IReadOnlyDictionary<int, Product> productsById,
        IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>> promotionsByProductId, DateTime nowUtc,
        IReadOnlyCollection<PromoCode>? promoCodes = null)
    {
        var lines = new List<CartLine>();
        foreach (var request in requests)
        {
            var line = BuildLine(request, productsById, promotionsByProductId, nowUtc, promoCodes);
            if (line is not null)
            {
                lines.Add(line);
            }
        }

        var total = lines.Sum(l => l.TotalKopecks);
        var availableTotal = lines.Where(l => l.Available).Sum(l => l.TotalKopecks);
        return new CartSummary(lines, total, availableTotal);
    }

    private static CartLine? BuildLine(
        CartLineRequest request, IReadOnlyDictionary<int, Product> productsById,
        IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>> promotionsByProductId, DateTime nowUtc,
        IReadOnlyCollection<PromoCode>? promoCodes)
    {
        if (!productsById.TryGetValue(request.ProductId, out var product))
        {
            return null;
        }

        var variant = request.VariantId is int variantId
            ? product.Variants.FirstOrDefault(v => v.Id == variantId)
            : null;
        var variantRemoved = request.VariantId is not null && variant is null;

        var quantity = Math.Clamp(request.Quantity, MinQuantity, MaxQuantity);
        var stock = variant?.StockQuantity ?? product.StockQuantity;
        var (available, reason) = Availability(product, variantRemoved, stock);

        // Акции применяются только к цене самого товара — у PromotionProducts нет варианта,
        // вариант с собственной ценой их не видит (явное сужение области действия).
        long listPriceKopecks;
        long discountKopecks;
        if (variant is not null)
        {
            listPriceKopecks = variant.PriceKopecks;
            discountKopecks = 0;
        }
        else
        {
            // request.ProductId, не product.Id — тот же приём, что и поиск товара в productsById
            // чуть выше: у несохранённой сущности (например, в юнит-тестах) Id ещё 0, ключ словаря
            // акций собран по тем же идентификаторам, что запрос, не по значению, зависящему от EF.
            var promotions = promotionsByProductId.GetValueOrDefault(request.ProductId, []);
            var promoCode = promoCodes?.FirstOrDefault(c => c.SellerId == product.SellerId);
            var quote = product.PriceAt(nowUtc, promotions, promoCode);
            listPriceKopecks = quote.ListPriceKopecks;
            discountKopecks = quote.DiscountKopecks;
        }

        var unitKopecks = listPriceKopecks - discountKopecks;

        // Пустое имя варианта заменяется именем товара — тем же приёмом, что уже применяется
        // на карточке товара, на случай будущих данных без валидации конструктора домена.
        var variantName = variant is null
            ? null
            : (string.IsNullOrWhiteSpace(variant.Name) ? product.Name : variant.Name);

        // Эхо исходных идентификаторов запроса, не сущностей: у товара без вариантов и у снятого
        // варианта совпадают с ними всегда, а для удалённого варианта только так браузер узнаёт
        // в ответе именно ту строку localStorage, которую спрашивал (для «Удалить»/пересчёта).
        return new CartLine(
            request.ProductId,
            request.VariantId,
            product.Name,
            variantName,
            product.Sku,
            product.Slug,
            product.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault(),
            unitKopecks,
            listPriceKopecks,
            discountKopecks,
            quantity,
            unitKopecks * quantity,
            product.SellerId,
            product.Seller.Name,
            product.Seller.Slug,
            available,
            reason,
            AvailabilityNote(product),
            product.Seller.PaymentTerms,
            product.Seller.DeliveryTerms);
    }

    /// <summary>Подпись срока для строки корзины: под заказ — всегда, со склада — только при названном сроке.</summary>
    private static string? AvailabilityNote(Product product) =>
        product.Availability == AvailabilityMode.MadeToOrder
            ? product.LeadTimeDays is int made ? $"Под заказ · изготовление {made} дн." : "Под заказ"
            : product.LeadTimeDays is int ship ? $"Отгрузка через {ship} дн." : null;

    private static (bool Available, string? Reason) Availability(Product product, bool variantRemoved, int stock)
    {
        if (!product.IsActive)
        {
            return (false, "Товар снят с продажи");
        }

        if (product.Seller.State != SellerState.Active)
        {
            return (false, "Продавец сейчас недоступен");
        }

        if (variantRemoved)
        {
            return (false, "Этот вариант больше недоступен");
        }

        // Под заказ остаток не ограничивает: товар изготавливается или поставляется после заказа.
        if (stock <= 0 && product.Availability != AvailabilityMode.MadeToOrder)
        {
            return (false, "Нет в наличии");
        }

        return (true, null);
    }
}
