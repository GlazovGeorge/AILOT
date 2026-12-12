using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Связывание пилотов и эскроу с клиентской записью по точному имени без крайних пробелов — то же
/// правило, что выполняет миграция для уже существующих строк. Снимок имени (<see cref="Escrow.ClientName"/>)
/// не переписывается: привязка только выставляет внешний ключ. Клиента нет — путь продолжается без
/// связи, сид/оформление из-за отсутствующей записи не падает.
/// </summary>
public static class CustomerLinks
{
    /// <summary>
    /// Находит клиента по точному имени без крайних пробелов: при совпадении имён выигрывает
    /// запись с наименьшим идентификатором — тот же детерминированный выбор, что в миграции.
    /// </summary>
    public static async Task<Customer?> FindByNameAsync(
        AilotDbContext db, string? name, CancellationToken cancellationToken)
    {
        var trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var exact = await db.Customers
            .Where(c => c.Name == trimmed)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (exact is not null)
        {
            return exact;
        }

        // Имя могло быть сохранено с пробелами по краям — сравниваем уже без них, на клиенте:
        // текстовая колонка несёт свою ICU-коллацию, и серверное сравнение с константой зависит
        // от неё, а имя клиента — идентификатор записи, а не поисковый текст.
        var candidates = await db.Customers
            .Where(c => c.Name.Contains(trimmed))
            .ToListAsync(cancellationToken);
        return candidates
            .Where(c => string.Equals(c.Name.Trim(), trimmed, StringComparison.Ordinal))
            .OrderBy(c => c.Id)
            .FirstOrDefault();
    }

    /// <summary>
    /// Привязывает один эскроу к клиенту по снимку имени, если связь ещё не установлена. Возвращает
    /// найденного клиента или <c>null</c>, если записи с таким именем нет.
    /// </summary>
    public static async Task<Customer?> AttachToCustomerByNameAsync(
        AilotDbContext db, Escrow escrow, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(escrow);

        if (escrow.CustomerId is not null)
        {
            return escrow.Customer;
        }

        var customer = await FindByNameAsync(db, escrow.ClientName, cancellationToken);
        if (customer is not null)
        {
            escrow.AttachCustomer(customer);
        }

        return customer;
    }

    /// <summary>
    /// Builds links for every escrow that has a name matching a customer but no customer yet.
    /// Idempotent: rows that already have a link are never touched, so a startup after the backfill
    /// does no customer lookup at all. Returns the number of newly linked escrows.
    /// </summary>
    public static async Task<int> LinkEscrowsByNameAsync(AilotDbContext db, CancellationToken cancellationToken)
    {
        var pending = await db.Escrows
            .Where(e => e.CustomerId == null)
            .ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return 0;
        }

        var customers = await db.Customers.ToListAsync(cancellationToken);
        var byName = customers
            .GroupBy(c => c.Name.Trim(), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(c => c.Id).First(), StringComparer.Ordinal);

        var linked = 0;
        foreach (var escrow in pending)
        {
            if (byName.TryGetValue(escrow.ClientName.Trim(), out var customer))
            {
                escrow.AttachCustomer(customer);
                linked++;
            }
        }

        if (linked > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return linked;
    }

    /// <summary>
    /// Links pilots that have no customer yet to the customer of one of their escrows — у пилота нет
    /// снимка имени заказчика, поэтому источник связи тот же, что в миграции: деньги пилота.
    /// Idempotent by the null check; deterministic pick (the earliest escrow) keeps the choice stable.
    /// Returns the number of newly linked pilots.
    /// </summary>
    public static async Task<int> LinkPilotsByEscrowAsync(AilotDbContext db, CancellationToken cancellationToken)
    {
        var pending = await db.Pilots
            .Where(p => p.CustomerId == null)
            .ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return 0;
        }

        var links = await db.Escrows
            .Where(e => e.PilotId != null && e.CustomerId != null)
            .Select(e => new { PilotId = e.PilotId!.Value, e.CustomerId, e.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        if (links.Count == 0)
        {
            return 0;
        }

        var customerIdByPilot = links
            .GroupBy(link => link.PilotId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(link => link.CreatedAtUtc).Select(link => link.CustomerId!.Value).First());

        var customerIds = customerIdByPilot.Values.Distinct().ToList();
        var customers = (await db.Customers
                .Where(c => customerIds.Contains(c.Id))
                .ToListAsync(cancellationToken))
            .ToDictionary(c => c.Id);

        var linked = 0;
        foreach (var pilot in pending)
        {
            if (customerIdByPilot.TryGetValue(pilot.Id, out var customerId)
                && customers.TryGetValue(customerId, out var customer))
            {
                pilot.AttachCustomer(customer);
                linked++;
            }
        }

        if (linked > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return linked;
    }
}
