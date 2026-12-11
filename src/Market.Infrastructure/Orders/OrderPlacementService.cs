using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Orders;

/// <inheritdoc cref="IOrderPlacement"/>
internal sealed class OrderPlacementService(
    MarketDbContext db, ICustomerDirectory customerDirectory, IPromoCodeQueries promoCodes,
    ILogger<OrderPlacementService> logger)
    : IOrderPlacement
{
    public async Task<PlacedCheckout> PlaceAsync(
        CustomerContact contact, IReadOnlyList<CartItem> items, int? customerId, Guid reference, string? promoCode,
        CancellationToken cancellationToken)
    {
        if (reference != Guid.Empty)
        {
            var replay = await FindPlacedAsync(reference, cancellationToken);
            if (replay is not null)
            {
                // Повторная отправка той же формы — ответ тот же, что в первый раз: ни вторых
                // заказов, ни второго применения промокода.
                return replay;
            }
        }

        var requests = items.Select(i => new CartLineRequest(i.ProductId, i.VariantId, i.Quantity)).ToList();

        var productIds = requests.Select(r => r.ProductId).Distinct().ToList();
        var products = await db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Include(p => p.Seller)
            .Include(p => p.Variants)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var nowUtc = DateTime.UtcNow;
        var promotions = await CartPricingService.PromotionsByProductIdAsync(db, productIds, cancellationToken);

        IReadOnlyList<PromoCode> codes = [];
        if (!string.IsNullOrWhiteSpace(promoCode))
        {
            codes = await promoCodes.FindApplicableAsync(promoCode, nowUtc, cancellationToken);
            if (codes.Count == 0)
            {
                throw new PromoCodeRejectedException("Промокод не найден, не действует сейчас или исчерпан.");
            }
        }

        var summary = CartLineCalculator.Calculate(requests, products, promotions, nowUtc, codes);
        var groups = CheckoutCalculator.GroupBySeller(summary);

        // Вызывающая сторона (страница оформления) уже сверила состав перед вызовом — сюда
        // попадают только проверенные корзины. Пустой результат здесь означает, что состав
        // изменился в узком окне между проверкой и записью; молча оформлять нечего.
        if (groups.Count == 0)
        {
            throw new InvalidOperationException(
                "Оформление отклонено: ни одной доступной позиции не осталось к моменту записи заказа.");
        }

        if (codes.Count > 0 && !groups.Any(g => codes.Any(c => c.SellerId == g.Key)))
        {
            throw new PromoCodeRejectedException("Промокод не относится ни к одному продавцу из корзины.");
        }

        DateTime consentAcceptedAtUtc;
        if (customerId is int knownCustomerId)
        {
            var customer = await db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == knownCustomerId, cancellationToken)
                ?? throw new InvalidOperationException($"Клиентская запись {knownCustomerId} не найдена.");
            consentAcceptedAtUtc = customer.ConsentAtUtc
                ?? throw new InvalidOperationException($"У клиента {knownCustomerId} нет согласия на обработку данных.");
        }
        else
        {
            consentAcceptedAtUtc = DateTime.UtcNow;
        }

        if (reference == Guid.Empty)
        {
            reference = Guid.NewGuid();
        }

        var placedOrders = new List<PlacedOrder>();
        var orderIds = new List<int>();
        var usedCodeIds = new List<int>();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var group in groups)
        {
            var number = await NextOrderNumberAsync(cancellationToken);

            // Contact — принадлежащий (OwnsOne) объект-значение с OrderId в составе ключа: один
            // и тот же CLR-экземпляр нельзя присвоить второму Order, EF Core бросает
            // InvalidOperationException при попытке перепривязать уже отслеживаемую владеемую
            // сущность к новому владельцу. Каждому заказу — свой снимок контактов.
            var orderContact = new CustomerContact(contact.Name, contact.Phone, contact.Email, contact.Comment);
            var order = new Order(number, reference, group.Key, orderContact, consentAcceptedAtUtc);
            if (customerId is int ownCustomerId)
            {
                order.AttachCustomer(ownCustomerId);
            }

            var code = codes.FirstOrDefault(c => c.SellerId == group.Key);
            long promoDiscountKopecks = 0;

            foreach (var line in group)
            {
                var product = products[line.ProductId];
                var variant = line.VariantId is int variantId
                    ? product.Variants.FirstOrDefault(v => v.Id == variantId)
                    : null;

                order.AddLine(
                    product.Id, variant?.Id, product.Name, line.VariantName ?? string.Empty,
                    product.Sku, line.UnitKopecks, line.Quantity, line.ListPriceKopecks, line.DiscountKopecks);

                // Доля промокода — то, на сколько строка стала дешевле, чем была бы по одним акциям
                // (действует наибольшая скидка, не сумма; вариант кода не видит).
                if (code is not null && variant is null)
                {
                    var withoutCode = product.PriceAt(nowUtc, promotions.GetValueOrDefault(product.Id, []));
                    promoDiscountKopecks += Math.Max(0, line.DiscountKopecks - withoutCode.DiscountKopecks) * line.Quantity;
                }
            }

            if (code is not null)
            {
                order.ApplyPromoCode(code.Id, code.Code, promoDiscountKopecks);
                usedCodeIds.Add(code.Id);
            }

            db.Orders.Add(order);
            await db.SaveChangesAsync(cancellationToken);

            placedOrders.Add(new PlacedOrder(order.Number, group.First().SellerName, order.TotalKopecks));
            orderIds.Add(order.Id);
        }

        // Счётчик применений растёт в той же транзакции и только если лимит ещё не исчерпан —
        // два одновременных оформления с последним применением не проходят оба.
        foreach (var codeId in usedCodeIds)
        {
            var affected = await db.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE "PromoCodes" SET "Uses" = "Uses" + 1 WHERE "Id" = {codeId} AND ("MaxUses" = 0 OR "Uses" < "MaxUses")""",
                cancellationToken);
            if (affected == 0)
            {
                throw new PromoCodeRejectedException("Лимит применений промокода только что исчерпан.");
            }
        }

        await transaction.CommitAsync(cancellationToken);

        // Вошедший покупатель уже привязан к заказам выше (AttachCustomer) — точный клиент известен
        // из сессии, дальнейший поиск по контактам ни к чему и мог бы привязать заказ не туда.
        if (customerId is null)
        {
            try
            {
                await customerDirectory.AttachAsync(contact, orderIds, cancellationToken);
            }
            catch (Exception ex)
            {
                // Неудача привязки к клиентской базе не отменяет уже зафиксированный заказ — тем же
                // правилом, что и письмо-уведомление.
                logger.LogWarning(ex, "Не удалось привязать оформление {Reference} к клиентской базе.", reference);
            }
        }

        return new PlacedCheckout(reference, placedOrders);
    }

    private async Task<PlacedCheckout?> FindPlacedAsync(Guid reference, CancellationToken cancellationToken)
    {
        var existing = await db.Orders.AsNoTracking()
            .Where(o => o.CheckoutReference == reference)
            .OrderBy(o => o.Id)
            .Select(o => new { o.Number, o.SellerId, o.TotalKopecks })
            .ToListAsync(cancellationToken);
        if (existing.Count == 0)
        {
            return null;
        }

        var sellerIds = existing.Select(o => o.SellerId).Distinct().ToList();
        var sellerNames = await db.Sellers.AsNoTracking()
            .Where(s => sellerIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        return new PlacedCheckout(
            reference,
            existing.Select(o => new PlacedOrder(o.Number, sellerNames.GetValueOrDefault(o.SellerId, "Продавец"), o.TotalKopecks)).ToList());
    }

    private async Task<string> NextOrderNumberAsync(CancellationToken cancellationToken)
    {
        var value = await db.Database.SqlQueryRaw<long>("SELECT nextval('order_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        return $"ЗК-{value}";
    }
}
