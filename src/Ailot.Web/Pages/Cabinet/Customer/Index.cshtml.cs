using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer;

/// <summary>Обзор кабинета заказчика: заявки, пилоты, оплаты и документы в одном месте.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class IndexModel(
    IBuyerAccountService buyerAccounts,
    IBuyerOrderService buyerOrders,
    AilotDbContext db) : CustomerCabinetPageModel
{
    private const int RecentCount = 5;

    public BuyerProfile? Profile { get; private set; }

    public CustomerCabinetQueries.OrderSnapshot OrderSnapshot { get; private set; } = new(0, 0, 0, 0, 0, null);

    public IReadOnlyList<BuyerOrderItem> RecentOrders { get; private set; } = [];

    public IReadOnlyList<CustomerCabinetQueries.PilotRow> Pilots { get; private set; } = [];

    public IReadOnlyList<CustomerCabinetQueries.DocumentRow> RecentDocuments { get; private set; } = [];

    public IReadOnlyList<CustomerCabinetQueries.EscrowRow> Escrows { get; private set; } = [];

    public int DocumentCount { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        if (Profile is null)
        {
            return;
        }

        OrderSnapshot = await CustomerCabinetQueries.OrderSnapshotAsync(db, Profile.Id, cancellationToken);
        RecentOrders = (await buyerOrders.ListAsync(CurrentUserId, 1, cancellationToken)).Items
            .Take(RecentCount)
            .ToList();
        Pilots = await CustomerCabinetQueries.PilotsAsync(db, Profile.Name, cancellationToken);
        Escrows = await CustomerCabinetQueries.EscrowsAsync(db, Profile.Name, cancellationToken);
        var documents = await CustomerCabinetQueries.DocumentsAsync(db, Profile.Name, cancellationToken);
        DocumentCount = documents.Count;
        RecentDocuments = documents.Take(RecentCount).ToList();
    }
}
