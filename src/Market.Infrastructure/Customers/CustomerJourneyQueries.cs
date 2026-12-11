using Market.Application;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Customers;

/// <inheritdoc cref="ICustomerJourneyQueries"/>
internal sealed class CustomerJourneyQueries(MarketDbContext db) : ICustomerJourneyQueries
{
    // Тот же ключ ObjectType, что пишет CustomerConsoleService в AuditRecord ("Customer") —
    // сверх обычной строки объекта здесь ничего не изобретается.
    private const string AuditObjectType = "Customer";

    public async Task<Paged<CustomerJourneySummary>> ListCustomersAsync(int page, CancellationToken cancellationToken)
    {
        // Корреляционные подзапросы на max-дату вместо трёх раздельных обходов на клиента, но
        // сама сортировка по «максимуму из трёх колонок» — уже в памяти: SQL-выражение для этого
        // громоздко и нечитаемо, а число клиентов на площадке не оправдывает такой цены (тот же
        // компромисс, что у единственного воркера очереди операций).
        var rows = await db.Customers.AsNoTracking()
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.CreatedAtUtc,
                LastOrderEventAtUtc = db.OrderStatusHistory
                    .Where(h => h.Order.CustomerId == c.Id)
                    .Select(h => (DateTime?)h.CreatedAtUtc)
                    .Max(),
                LastAuditAtUtc = db.AuditEntries
                    .Where(e => e.ObjectType == AuditObjectType && e.ObjectId == c.Id.ToString())
                    .Select(e => (DateTime?)e.CreatedAtUtc)
                    .Max(),
            })
            .ToListAsync(cancellationToken);

        var summaries = rows
            .Select(c =>
            {
                var (atUtc, type) = LatestOf(c.CreatedAtUtc, c.LastOrderEventAtUtc, c.LastAuditAtUtc);
                return new CustomerJourneySummary(c.Id, c.Name, atUtc, type);
            })
            .OrderByDescending(s => s.LastActionAtUtc)
            .ToList();

        var pageNumber = Math.Max(page, 1);
        var totalPages = summaries.Count == 0 ? 1 : (int)Math.Ceiling(summaries.Count / (double)Paging.PageSize);
        var items = summaries.Skip((pageNumber - 1) * Paging.PageSize).Take(Paging.PageSize).ToList();

        return new Paged<CustomerJourneySummary>(items, pageNumber, totalPages);
    }

    public async Task<IReadOnlyList<CustomerJourneyEvent>> ForCustomerAsync(
        int customerId, DateOnly? from, DateOnly? to, IReadOnlyCollection<CustomerJourneyEventType>? types,
        CancellationToken cancellationToken)
    {
        var events = new List<CustomerJourneyEvent>();

        var createdAtUtc = await db.Customers.AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => (DateTime?)c.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (createdAtUtc is { } customerCreatedAtUtc)
        {
            events.Add(new CustomerJourneyEvent(
                CustomerJourneyEventType.CustomerCreated, customerCreatedAtUtc, null, null, null, null, null));
        }

        var orderEvents = await db.OrderStatusHistory.AsNoTracking()
            .Where(h => h.Order.CustomerId == customerId)
            .Select(h => new { h.OrderId, h.Order.Number, h.FromStatus, h.ToStatus, h.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        events.AddRange(orderEvents.Select(h => h.FromStatus is null
            ? new CustomerJourneyEvent(
                CustomerJourneyEventType.OrderPlaced, h.CreatedAtUtc, h.OrderId, h.Number, null, h.ToStatus, null)
            : new CustomerJourneyEvent(
                CustomerJourneyEventType.OrderStatusChanged, h.CreatedAtUtc, h.OrderId, h.Number, h.FromStatus,
                h.ToStatus, null)));

        var auditEvents = await db.AuditEntries.AsNoTracking()
            .Where(e => e.ObjectType == AuditObjectType && e.ObjectId == customerId.ToString())
            .Select(e => new { e.CreatedAtUtc, e.Description })
            .ToListAsync(cancellationToken);
        events.AddRange(auditEvents.Select(e => new CustomerJourneyEvent(
            CustomerJourneyEventType.ConsoleAction, e.CreatedAtUtc, null, null, null, null, e.Description)));

        IEnumerable<CustomerJourneyEvent> filtered = events;
        if (types is { Count: > 0 })
        {
            filtered = filtered.Where(e => types.Contains(e.Type));
        }

        if (from is { } fromDate)
        {
            var fromUtc = DateTime.SpecifyKind(fromDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            filtered = filtered.Where(e => e.AtUtc >= fromUtc);
        }

        if (to is { } toDate)
        {
            var toExclusiveUtc = DateTime.SpecifyKind(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            filtered = filtered.Where(e => e.AtUtc < toExclusiveUtc);
        }

        return filtered.OrderByDescending(e => e.AtUtc).ToList();
    }

    private static (DateTime AtUtc, CustomerJourneyEventType Type) LatestOf(
        DateTime createdAtUtc, DateTime? lastOrderEventAtUtc, DateTime? lastAuditAtUtc)
    {
        var result = (AtUtc: createdAtUtc, Type: CustomerJourneyEventType.CustomerCreated);

        if (lastOrderEventAtUtc is { } orderAtUtc && orderAtUtc > result.AtUtc)
        {
            // Заказ мог оформиться (FromStatus == null) или сменить статус позже — список
            // клиентов не различает эти два случая, только карточка с полной хронологией.
            result = (orderAtUtc, CustomerJourneyEventType.OrderStatusChanged);
        }

        if (lastAuditAtUtc is { } auditAtUtc && auditAtUtc > result.AtUtc)
        {
            result = (auditAtUtc, CustomerJourneyEventType.ConsoleAction);
        }

        return result;
    }
}
