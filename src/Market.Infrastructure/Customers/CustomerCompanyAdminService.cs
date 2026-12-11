using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Customers;

/// <inheritdoc cref="ICustomerCompanyAdminService"/>
internal sealed class CustomerCompanyAdminService(MarketDbContext db, IAuditLog auditLog) : ICustomerCompanyAdminService
{
    public async Task<CustomerCompanyAdminPage> ListAsync(
        string? search, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken)
    {
        var filtered = ApplySearch(db.CustomerCompanies.AsNoTracking(), search);
        var totalCount = await filtered.CountAsync(cancellationToken);

        // Where→Join→OrderBy→Select→Skip→Take анонимными типами до материализующего Select —
        // тот же приём, что в ProductConsoleService/CustomerConsoleService.
        var joined =
            from company in filtered
            join customer in db.Customers.AsNoTracking() on company.CustomerId equals customer.Id
            select new { Company = company, CustomerName = customer.Name };

        var descending = direction == "desc";
        var ordered = sort switch
        {
            "customer" => descending
                ? joined.OrderByDescending(x => x.CustomerName)
                : joined.OrderBy(x => x.CustomerName),
            "inn" => descending
                ? joined.OrderByDescending(x => x.Company.Inn)
                : joined.OrderBy(x => x.Company.Inn),
            _ => descending
                ? joined.OrderByDescending(x => x.Company.Name)
                : joined.OrderBy(x => x.Company.Name),
        };

        var page = Math.Max(pageNumber, 1);
        var rows = await ordered
            .Select(x => new
            {
                x.Company.Id,
                x.Company.CustomerId,
                x.CustomerName,
                x.Company.Name,
                x.Company.Inn,
                RowVersion = EF.Property<uint>(x.Company, "xmin"),
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new CustomerCompanyAdminItem(r.Id, r.CustomerId, r.CustomerName, r.Name, r.Inn, r.RowVersion))
            .ToList();

        return new CustomerCompanyAdminPage(items, totalCount);
    }

    public async Task<IReadOnlyList<CustomerCompanyAdminItem>> ListByCustomerAsync(
        int customerId, CancellationToken cancellationToken)
    {
        var rows = await (
            from company in db.CustomerCompanies.AsNoTracking()
            join customer in db.Customers.AsNoTracking() on company.CustomerId equals customer.Id
            where company.CustomerId == customerId
            orderby company.Name
            select new
            {
                company.Id,
                company.CustomerId,
                CustomerName = customer.Name,
                company.Name,
                company.Inn,
                RowVersion = EF.Property<uint>(company, "xmin"),
            }).ToListAsync(cancellationToken);

        return rows
            .Select(r => new CustomerCompanyAdminItem(r.Id, r.CustomerId, r.CustomerName, r.Name, r.Inn, r.RowVersion))
            .ToList();
    }

    public async Task<CustomerCompanyAdminItem?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var found = await (
            from company in db.CustomerCompanies.AsNoTracking()
            join customer in db.Customers.AsNoTracking() on company.CustomerId equals customer.Id
            where company.Id == id
            select new
            {
                company.Id,
                company.CustomerId,
                CustomerName = customer.Name,
                company.Name,
                company.Inn,
                RowVersion = EF.Property<uint>(company, "xmin"),
            }).FirstOrDefaultAsync(cancellationToken);

        return found is null
            ? null
            : new CustomerCompanyAdminItem(found.Id, found.CustomerId, found.CustomerName, found.Name, found.Inn, found.RowVersion);
    }

    public async Task<IReadOnlyList<CustomerSearchOption>> SearchCustomersAsync(
        string? search, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return [];
        }

        var raw = search.Trim();
        var pattern = "%" + EscapeLike(raw) + "%";
        var normalizedPhoneFragment = ContactNormalizer.NormalizePhone(raw);

        var matches = await db.Customers.AsNoTracking()
            .Where(c =>
                EF.Functions.ILike(c.Name, pattern, @"\")
                || (c.Email != null && EF.Functions.ILike(c.Email, pattern, @"\"))
                || (normalizedPhoneFragment != null && c.NormalizedPhone != null
                    && c.NormalizedPhone.Contains(normalizedPhoneFragment)))
            .OrderBy(c => c.Name)
            .Take(20)
            .Select(c => new CustomerSearchOption(c.Id, c.Name))
            .ToListAsync(cancellationToken);

        return matches;
    }

    public async Task<CustomerSearchOption?> GetCustomerOptionAsync(int customerId, CancellationToken cancellationToken) =>
        await db.Customers.AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => new CustomerSearchOption(c.Id, c.Name))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<CustomerCompanyOperationResult> CreateAsync(
        int customerId, string name, string inn, CancellationToken cancellationToken)
    {
        if (!await db.Customers.AsNoTracking().AnyAsync(c => c.Id == customerId, cancellationToken))
        {
            return CustomerCompanyOperationResult.Failure("Клиент не найден.");
        }

        CustomerCompany company;
        try
        {
            company = new CustomerCompany(customerId, name, inn);
        }
        catch (ArgumentException ex)
        {
            return CustomerCompanyOperationResult.Failure(ex.Message);
        }

        db.CustomerCompanies.Add(company);
        await db.SaveChangesAsync(cancellationToken);

        return CustomerCompanyOperationResult.CreatedResult(company.Id);
    }

    public async Task<CustomerCompanyOperationResult> UpdateAsync(
        int id, string name, string inn, uint rowVersion, CancellationToken cancellationToken)
    {
        var company = await db.CustomerCompanies.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (company is null)
        {
            return CustomerCompanyOperationResult.NotFound();
        }

        db.Entry(company).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            company.UpdateDetails(name, inn);
        }
        catch (ArgumentException ex)
        {
            return CustomerCompanyOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(company).State = EntityState.Detached;
            return CustomerCompanyOperationResult.ConflictResult();
        }

        return CustomerCompanyOperationResult.Success();
    }

    public async Task<CustomerCompanyOperationResult> DeleteAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var company = await db.CustomerCompanies.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (company is null)
        {
            return CustomerCompanyOperationResult.NotFound();
        }

        db.CustomerCompanies.Remove(company);
        await db.SaveChangesAsync(cancellationToken);

        // ИНН — реквизит организации, допустим в записи; имя клиента — нет, только номер (карточка).
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "CustomerCompanyDelete", "CustomerCompany", id.ToString(),
                $"Юрлицо «{company.Name}» (ИНН {company.Inn}) удалено у клиента #{company.CustomerId}"),
            cancellationToken);

        return CustomerCompanyOperationResult.Success();
    }

    private static IQueryable<CustomerCompany> ApplySearch(IQueryable<CustomerCompany> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var pattern = "%" + EscapeLike(search.Trim()) + "%";
        return query.Where(c => EF.Functions.ILike(c.Name, pattern, @"\") || EF.Functions.ILike(c.Inn, pattern, @"\"));
    }

    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
