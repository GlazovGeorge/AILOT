using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Orders;

/// <inheritdoc cref="IOrderConsoleService"/>
internal sealed class OrderConsoleService(MarketDbContext db, IAuditLog auditLog) : IOrderConsoleService
{
    public async Task<OrderConsolePage> ListAsync(
        OrderConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken)
    {
        var filtered = ApplyFilter(db.Orders.AsNoTracking(), filter);
        var totalCount = await filtered.CountAsync(cancellationToken);

        var joined =
            from o in filtered
            join s in db.Sellers.AsNoTracking() on o.SellerId equals s.Id
            select new { Order = o, SellerName = s.Name };

        // Именованная запись здесь не годится: EF транслирует OrderBy, только пока проекция остаётся
        // анонимным типом до самого материализующего Select — попытка сконструировать свою запись
        // раньше и затем прочитать с неё свойство внутри OrderBy валилась с «could not be translated»
        // (проверено этим же тестом). Порядок Where → Join → OrderBy → Select → Skip → Take — рабочий.
        var descending = direction == "desc";
        var ordered = sort switch
        {
            "total" => descending
                ? joined.OrderByDescending(x => x.Order.TotalKopecks)
                : joined.OrderBy(x => x.Order.TotalKopecks),
            "status" => descending
                ? joined.OrderByDescending(x => x.Order.Status)
                : joined.OrderBy(x => x.Order.Status),
            "seller" => descending
                ? joined.OrderByDescending(x => x.SellerName)
                : joined.OrderBy(x => x.SellerName),
            _ => descending
                ? joined.OrderByDescending(x => x.Order.CreatedAtUtc)
                : joined.OrderBy(x => x.Order.CreatedAtUtc),
        };

        var page = Math.Max(pageNumber, 1);
        // Строки заказа не подгружены (Include не вызывался) — материализованная сущность отдала бы
        // пустую коллекцию; счётчик строится подзапросом здесь же, на сервере (то же верно для Export).
        var rows = await ordered
            .Select(x => new
            {
                x.Order.Id,
                x.Order.Number,
                x.Order.CreatedAtUtc,
                CustomerName = x.Order.Contact.Name,
                x.Order.SellerId,
                x.SellerName,
                LineCount = x.Order.Lines.Count(),
                x.Order.TotalKopecks,
                x.Order.Status,
                x.Order.CheckoutReference,
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var positions = await CheckoutPositionsAsync(rows.Select(r => r.CheckoutReference), cancellationToken);

        var items = rows
            .Select(r =>
            {
                var (position, total) = positions[r.Id];
                return new OrderConsoleItem(
                    r.Id, r.Number, r.CreatedAtUtc, r.CustomerName, r.SellerId, r.SellerName, r.LineCount,
                    r.TotalKopecks, r.Status, r.CheckoutReference, position, total);
            })
            .ToList();

        return new OrderConsolePage(items, totalCount);
    }

    public async Task<OrderConsoleDetails?> GetAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var sellerName = await db.Sellers.AsNoTracking()
            .Where(s => s.Id == order.SellerId)
            .Select(s => s.Name)
            .FirstAsync(cancellationToken);

        var siblings = await (
            from o in db.Orders.AsNoTracking()
            join s in db.Sellers.AsNoTracking() on o.SellerId equals s.Id
            where o.CheckoutReference == order.CheckoutReference && o.Id != order.Id
            orderby o.Id
            select new OrderConsoleSibling(o.Id, o.Number, s.Name))
            .ToListAsync(cancellationToken);

        var changerIds = order.StatusHistory
            .Where(h => h.ChangedByUserId != null)
            .Select(h => h.ChangedByUserId!)
            .Distinct()
            .ToList();
        var changerNames = changerIds.Count == 0
            ? new Dictionary<string, string>()
            : await db.Users.AsNoTracking()
                .Where(u => changerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.UserName ?? u.Id, cancellationToken);

        var history = order.StatusHistory
            .OrderBy(h => h.CreatedAtUtc)
            .Select(h => new OrderConsoleStatusEntry(
                h.FromStatus, h.ToStatus, h.CreatedAtUtc,
                h.ChangedByUserId is null
                    ? "Оформление заказа"
                    : changerNames.GetValueOrDefault(h.ChangedByUserId, "Удалённая учётная запись")))
            .ToList();

        var productIds = order.Lines.Where(l => l.ProductId is not null).Select(l => l.ProductId!.Value).Distinct().ToList();
        var productSlugs = productIds.Count == 0
            ? new Dictionary<int, string>()
            : await db.Products.AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Slug.Value, cancellationToken);

        var lines = order.Lines
            .Select(l => new OrderConsoleLine(
                l.ProductName, l.VariantName, l.Sku, l.UnitPriceKopecks, l.Quantity, l.TotalKopecks, l.ProductId,
                l.ProductId is { } productId ? productSlugs.GetValueOrDefault(productId) : null,
                l.ListPriceKopecks, l.DiscountKopecks))
            .ToList();

        return new OrderConsoleDetails(
            order.Id, order.Number, order.CreatedAtUtc, order.ConsentAcceptedAtUtc, order.Status,
            order.AllowedNextStatuses, order.SellerId, sellerName, order.Contact.Name, order.Contact.Phone,
            order.Contact.Email, order.Contact.Comment, lines, order.TotalKopecks, order.CheckoutReference,
            siblings, history, order.PromoCode, order.PromoDiscountKopecks);
    }

    public async Task<OrderConsoleOperationResult> ChangeStatusAsync(
        int orderId, OrderStatus newStatus, string changedByUserId, string changedByUserName,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return OrderConsoleOperationResult.NotFound();
        }

        var previousStatus = order.Status;
        try
        {
            order.ChangeStatus(newStatus, changedByUserId);
        }
        catch (InvalidOperationException ex)
        {
            return OrderConsoleOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditLog.WriteAsync(
            new AuditRecord(
                changedByUserId, changedByUserName, "OrderStatusChange", "Order", order.Id.ToString(),
                $"Заказ «{order.Number}»: {previousStatus} → {newStatus}"),
            cancellationToken);

        return OrderConsoleOperationResult.Success();
    }

    public async Task<IReadOnlyList<OrderExportRow>> ExportAsync(
        OrderConsoleFilter filter, CancellationToken cancellationToken)
    {
        var filtered = ApplyFilter(db.Orders.AsNoTracking(), filter);

        return await (
            from o in filtered
            join s in db.Sellers.AsNoTracking() on o.SellerId equals s.Id
            orderby o.CreatedAtUtc descending
            select new OrderExportRow(
                o.Number, o.CreatedAtUtc, s.Name, o.Contact.Name, o.Contact.Phone, o.Contact.Email,
                o.Lines.Count, o.TotalKopecks, o.Status, o.CheckoutReference))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderConsoleItem>> ForPeriodAsync(
        DateTime fromUtcInclusive, DateTime toUtcExclusive, OrderStatus? status, int? sellerId,
        CancellationToken cancellationToken)
    {
        var filtered = db.Orders.AsNoTracking()
            .Where(o => o.CreatedAtUtc >= fromUtcInclusive && o.CreatedAtUtc < toUtcExclusive);

        if (status is { } filterStatus)
        {
            filtered = filtered.Where(o => o.Status == filterStatus);
        }

        if (sellerId is { } filterSellerId)
        {
            filtered = filtered.Where(o => o.SellerId == filterSellerId);
        }

        var joined =
            from o in filtered
            join s in db.Sellers.AsNoTracking() on o.SellerId equals s.Id
            orderby o.CreatedAtUtc
            select new { Order = o, SellerName = s.Name };

        var rows = await joined
            .Select(x => new
            {
                x.Order.Id,
                x.Order.Number,
                x.Order.CreatedAtUtc,
                CustomerName = x.Order.Contact.Name,
                x.Order.SellerId,
                x.SellerName,
                LineCount = x.Order.Lines.Count(),
                x.Order.TotalKopecks,
                x.Order.Status,
                x.Order.CheckoutReference,
            })
            .ToListAsync(cancellationToken);

        var positions = await CheckoutPositionsAsync(rows.Select(r => r.CheckoutReference), cancellationToken);

        return rows
            .Select(r =>
            {
                var (position, total) = positions[r.Id];
                return new OrderConsoleItem(
                    r.Id, r.Number, r.CreatedAtUtc, r.CustomerName, r.SellerId, r.SellerName, r.LineCount,
                    r.TotalKopecks, r.Status, r.CheckoutReference, position, total);
            })
            .ToList();
    }

    private static IQueryable<Order> ApplyFilter(IQueryable<Order> query, OrderConsoleFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Number))
        {
            query = query.Where(o => o.Number.Contains(filter.Number));
        }

        if (filter.DateFromUtc is { } dateFrom)
        {
            var fromUtc = DateTime.SpecifyKind(dateFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(o => o.CreatedAtUtc >= fromUtc);
        }

        if (filter.DateToUtc is { } dateTo)
        {
            // Верхняя граница — начало следующих суток, включая весь день `dateTo` целиком.
            var toUtcExclusive = DateTime.SpecifyKind(dateTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(o => o.CreatedAtUtc < toUtcExclusive);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(o => o.Status == status);
        }

        if (filter.SellerId is { } sellerId)
        {
            query = query.Where(o => o.SellerId == sellerId);
        }

        if (filter.CheckoutReference is { } checkoutReference)
        {
            query = query.Where(o => o.CheckoutReference == checkoutReference);
        }

        return query;
    }

    /// <summary>
    /// Позиция и общее число заказов внутри каждого их оформления («1 из 2») — считается по всем
    /// заказам оформления, не только по показанным на текущей странице списка, иначе счётчик
    /// был бы верен только пока оба заказа одного оформления попадают на одну и ту же страницу.
    /// </summary>
    private async Task<IReadOnlyDictionary<int, (int Position, int Total)>> CheckoutPositionsAsync(
        IEnumerable<Guid> checkoutReferences, CancellationToken cancellationToken)
    {
        var distinctReferences = checkoutReferences.Distinct().ToList();
        var result = new Dictionary<int, (int Position, int Total)>();
        if (distinctReferences.Count == 0)
        {
            return result;
        }

        var siblingIds = await db.Orders.AsNoTracking()
            .Where(o => distinctReferences.Contains(o.CheckoutReference))
            .Select(o => new { o.CheckoutReference, o.Id })
            .ToListAsync(cancellationToken);

        foreach (var group in siblingIds.GroupBy(x => x.CheckoutReference))
        {
            var ordered = group.OrderBy(x => x.Id).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                result[ordered[i].Id] = (i + 1, ordered.Count);
            }
        }

        return result;
    }
}
