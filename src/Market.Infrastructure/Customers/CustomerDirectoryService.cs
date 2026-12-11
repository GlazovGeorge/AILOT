using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Customers;

/// <inheritdoc cref="ICustomerDirectory"/>
internal sealed class CustomerDirectoryService(MarketDbContext db, ILogger<CustomerDirectoryService> logger)
    : ICustomerDirectory
{
    public Task AttachAsync(CustomerContact contact, IReadOnlyList<int> orderIds, CancellationToken cancellationToken) =>
        AttachInternalAsync(contact, orderIds, cancellationToken);

    public async Task BackfillAsync(CancellationToken cancellationToken)
    {
        // Один заказ за раз, той же привязкой, что и оформление, — заказы бэкфилла оформлены
        // в разное время и не обязаны делить контакт, в отличие от группы одного оформления.
        var pending = await db.Orders
            .Where(o => o.CustomerId == null)
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        foreach (var order in pending)
        {
            await AttachInternalAsync(order.Contact, [order.Id], cancellationToken);
        }
    }

    private async Task AttachInternalAsync(CustomerContact contact, IReadOnlyList<int> orderIds, CancellationToken cancellationToken)
    {
        if (orderIds.Count == 0)
        {
            return;
        }

        var normalizedEmail = ContactNormalizer.NormalizeEmail(contact.Email);
        var normalizedPhone = ContactNormalizer.NormalizePhone(contact.Phone);

        var byEmail = normalizedEmail is null
            ? null
            : await db.Customers.FirstOrDefaultAsync(c => c.NormalizedEmail == normalizedEmail, cancellationToken);
        var byPhone = normalizedPhone is null
            ? null
            : await db.Customers.FirstOrDefaultAsync(c => c.NormalizedPhone == normalizedPhone, cancellationToken);

        Customer? customer;
        if (byEmail is not null && byPhone is not null && byEmail.Id != byPhone.Id)
        {
            // Разные клиенты нашлись по разным полям одного контакта — привязываем по почте
            // (правило карточки), расхождение в лог без значений ПДн (только идентификаторы).
            logger.LogWarning(
                "Оформление с почтой и телефоном одного контакта указывает на разные записи клиента " +
                "(#{ByEmailId} по почте, #{ByPhoneId} по телефону) — привязано по почте.",
                byEmail.Id, byPhone.Id);
            customer = byEmail;
        }
        else
        {
            customer = byEmail ?? byPhone;
        }

        if (customer is null)
        {
            customer = new Customer(contact.Name, contact.Email, contact.Phone, string.Empty);
            db.Customers.Add(customer);
            // Отдельный SaveChanges — идентификатор нового клиента нужен до привязки заказов,
            // а прямой навигации Order → Customer нет (только ссылка Id), автоматической
            // подвязки по графу изменений ждать неоткуда.
            await db.SaveChangesAsync(cancellationToken);
        }

        var orders = await db.Orders.Where(o => orderIds.Contains(o.Id)).ToListAsync(cancellationToken);
        foreach (var order in orders)
        {
            order.AttachCustomer(customer.Id);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
