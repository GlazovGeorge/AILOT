using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Customers;

/// <inheritdoc cref="ICustomerConsoleService"/>
internal sealed class CustomerConsoleService(AilotDbContext db, IAuditLog auditLog, IReviewService reviews) : ICustomerConsoleService
{
    public async Task<CustomerConsolePage> ListAsync(
        CustomerConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken)
    {
        var filtered = ApplyFilter(db.Customers.AsNoTracking(), filter);
        var totalCount = await filtered.CountAsync(cancellationToken);

        // Where→Join→OrderBy→Select→Skip→Take анонимными типами до материализующего Select —
        // иначе EF не транслирует сортировку поверх подсчёта заказов (тот же приём, что в
        // ProductConsoleService/OrderConsoleService).
        var joined =
            from c in filtered
            select new { Customer = c, OrderCount = db.Orders.Count(o => o.CustomerId == c.Id) };

        var descending = direction == "desc";
        var ordered = sort switch
        {
            "orders" => descending ? joined.OrderByDescending(x => x.OrderCount) : joined.OrderBy(x => x.OrderCount),
            "created" => descending
                ? joined.OrderByDescending(x => x.Customer.CreatedAtUtc)
                : joined.OrderBy(x => x.Customer.CreatedAtUtc),
            "status" => descending
                ? joined.OrderByDescending(x => x.Customer.Status)
                : joined.OrderBy(x => x.Customer.Status),
            _ => descending ? joined.OrderByDescending(x => x.Customer.Name) : joined.OrderBy(x => x.Customer.Name),
        };

        var page = Math.Max(pageNumber, 1);
        var rows = await ordered
            .Select(x => new
            {
                x.Customer.Id,
                x.Customer.Name,
                x.Customer.Email,
                x.Customer.Phone,
                x.OrderCount,
                x.Customer.CreatedAtUtc,
                x.Customer.Status,
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new CustomerConsoleItem(r.Id, r.Name, r.Email, r.Phone, r.OrderCount, r.CreatedAtUtc, r.Status))
            .ToList();

        return new CustomerConsolePage(items, totalCount);
    }

    public async Task<CustomerConsoleDetails?> GetAsync(int customerId, CancellationToken cancellationToken)
    {
        var found = await db.Customers.AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => new { Customer = c, RowVersion = EF.Property<uint>(c, "xmin") })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new CustomerConsoleOrder(o.Id, o.Number, o.CreatedAtUtc, o.TotalKopecks, o.Status, o.ConsentAcceptedAtUtc))
            .ToListAsync(cancellationToken);

        var companies = await db.CustomerCompanies.AsNoTracking()
            .Where(c => c.CustomerId == customerId)
            .Select(c => new CustomerConsoleCompany(c.Id, c.Name, c.Inn))
            .ToListAsync(cancellationToken);

        var customer = found.Customer;
        return new CustomerConsoleDetails(
            customer.Id, customer.Name, customer.Email, customer.Phone, customer.Comment, customer.Status,
            customer.CreatedAtUtc, customer.ConsentAtUtc, customer.ConsentBasis, found.RowVersion, orders, companies,
            customer.BlockReason, customer.BlockedAtUtc,
            customer.DocumentCheckType, customer.DocumentCheckAtUtc, customer.DocumentCheckByUserName);
    }

    public async Task<CustomerConsoleOperationResult> CreateAsync(
        string name, string? email, string? phone, string? comment, string? consentBasis,
        CancellationToken cancellationToken)
    {
        Customer customer;
        try
        {
            customer = new Customer(name, email, phone, comment);
            if (!string.IsNullOrWhiteSpace(consentBasis))
            {
                customer.SetConsent(DateTime.UtcNow, consentBasis);
            }
        }
        catch (ArgumentException ex)
        {
            return CustomerConsoleOperationResult.Failure(ex.Message);
        }

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);

        return CustomerConsoleOperationResult.CreatedResult(customer.Id);
    }

    public async Task<CustomerConsoleOperationResult> UpdateAsync(
        int id, string name, string? email, string? phone, string? comment, uint rowVersion,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (customer is null)
        {
            return CustomerConsoleOperationResult.NotFound();
        }

        // Значение xmin, снятое при открытии карточки, — WHERE, который SaveChanges провалит,
        // если запись успели изменить (тот же приём, что CategoryAdminService.UpdateAsync).
        db.Entry(customer).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            customer.UpdateProfile(name, email, phone, comment);
        }
        catch (ArgumentException ex)
        {
            return CustomerConsoleOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(customer).State = EntityState.Detached;
            return CustomerConsoleOperationResult.ConflictResult();
        }

        return CustomerConsoleOperationResult.Success();
    }

    public Task<CustomerConsoleOperationResult> BlockAsync(
        int id, string reason, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken) =>
        ApplyActionAsync(
            id, rowVersion, customer => customer.Block(reason, DateTime.UtcNow),
            new AuditRecord(actingUserId, actingUserName, "CustomerBlock", "Customer", id.ToString(), $"Заказчик #{id} заблокирован"),
            cancellationToken, resetBuyerSession: true);

    public Task<CustomerConsoleOperationResult> UnblockAsync(
        int id, uint rowVersion, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyActionAsync(
            id, rowVersion, customer => customer.Unblock(),
            new AuditRecord(actingUserId, actingUserName, "CustomerUnblock", "Customer", id.ToString(), $"Заказчик #{id} разблокирован"),
            cancellationToken);

    public Task<CustomerConsoleOperationResult> MarkDocumentsCheckedAsync(
        int id, string documentType, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken) =>
        ApplyActionAsync(
            id, rowVersion, customer => customer.MarkDocumentsChecked(documentType, DateTime.UtcNow, actingUserName),
            new AuditRecord(
                actingUserId, actingUserName, "CustomerDocumentsChecked", "Customer", id.ToString(),
                $"Заказчик #{id}: отмечена проверка документов"),
            cancellationToken);

    public async Task<CustomerConsoleOperationResult> DeleteAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (customer is null)
        {
            return CustomerConsoleOperationResult.NotFound();
        }

        // Заказы не удаляются — контакты в них свой снимок (Order.Contact), не ссылка на клиента;
        // Orders.CustomerId станет NULL правилом FK (ON DELETE SET NULL), без обращения к Orders
        // отсюда — большому числу заказов клиента не нужна отдельная выборка на удаление.
        // Отзывы — иначе: снимок имени в них надо переписать на «Покупатель», FK SetNull этого
        // не сделает, поэтому псевдонимизация — отдельный явный вызов до самого удаления.
        await reviews.AnonymizeForCustomerAsync(id, cancellationToken);
        db.Customers.Remove(customer);
        await db.SaveChangesAsync(cancellationToken);

        // Без значений ПДн в тексте записи — только идентификатор, сама запись не должна стать источником утечки.
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "CustomerDelete", "Customer", id.ToString(), $"Заказчик #{id} удалён"),
            cancellationToken);

        return CustomerConsoleOperationResult.Success();
    }

    /// <summary>
    /// Общий путь действий-кнопок карточки: переход домена под токеном <c>xmin</c>, снятым при
    /// открытии карточки, сохранение и запись в журнал. Причина блокировки и тип документа в журнал
    /// не попадают — только факт и идентификатор: журнал не должен стать источником ПДн.
    /// <paramref name="resetBuyerSession"/> — сменить штамп безопасности привязанной учётной записи
    /// в той же транзакции: открытая сессия покупателя закрывается на следующем запросе (интервал
    /// проверки штампа — ноль, Program.cs), а не доживает до конца срока куки (решение владельца
    /// 2026-10-02: заблокированного выкинуть).
    /// </summary>
    private async Task<CustomerConsoleOperationResult> ApplyActionAsync(
        int id, uint rowVersion, Action<Customer> transition, AuditRecord audit, CancellationToken cancellationToken,
        bool resetBuyerSession = false)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (customer is null)
        {
            return CustomerConsoleOperationResult.NotFound();
        }

        db.Entry(customer).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            transition(customer);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            db.Entry(customer).State = EntityState.Detached;
            return CustomerConsoleOperationResult.Failure(UserMessage(ex));
        }

        if (resetBuyerSession && customer.UserId is not null)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == customer.UserId, cancellationToken);
            if (user is not null)
            {
                // То же, что UserManager.UpdateSecurityStampAsync, но в одной SaveChanges с блокировкой.
                user.SecurityStamp = Guid.NewGuid().ToString();
            }
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(customer).State = EntityState.Detached;
            return CustomerConsoleOperationResult.ConflictResult();
        }

        await auditLog.WriteAsync(audit, cancellationToken);
        return CustomerConsoleOperationResult.Success();
    }

    /// <summary>
    /// Текст для человека: <see cref="ArgumentException.Message"/> несёт приписку
    /// « (Parameter 'имя')», которой в сообщении консоли не место.
    /// </summary>
    private static string UserMessage(Exception ex)
    {
        if (ex is ArgumentException { ParamName: { } paramName } && ex.Message.EndsWith($" (Parameter '{paramName}')", StringComparison.Ordinal))
        {
            return ex.Message[..^$" (Parameter '{paramName}')".Length];
        }

        return ex.Message;
    }

    private static IQueryable<Customer> ApplyFilter(IQueryable<Customer> query, CustomerConsoleFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var raw = filter.Search.Trim();
            var pattern = "%" + EscapeLike(raw) + "%";
            var normalizedPhoneFragment = ContactNormalizer.NormalizePhone(raw);
            query = query.Where(c =>
                EF.Functions.ILike(c.Name, pattern, @"\")
                || (c.Email != null && EF.Functions.ILike(c.Email, pattern, @"\"))
                || (normalizedPhoneFragment != null && c.NormalizedPhone != null
                    && c.NormalizedPhone.Contains(normalizedPhoneFragment)));
        }

        if (filter.Status is { } status)
        {
            query = query.Where(c => c.Status == status);
        }

        return query;
    }

    // Та же копия, что ProductConsoleService/ProductAdminService — свой запросный модуль, не общий метод.
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
