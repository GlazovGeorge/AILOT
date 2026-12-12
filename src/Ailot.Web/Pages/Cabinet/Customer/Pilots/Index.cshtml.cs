using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Pilots;

/// <summary>Пилоты и эскроу-оплаты заказчика — только сделки его клиентской записи.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class IndexModel(
    IBuyerAccountService buyerAccounts,
    AilotDbContext db) : CustomerCabinetPageModel
{
    public BuyerProfile? Profile { get; private set; }

    public IReadOnlyList<CustomerCabinetQueries.PilotRow> Pilots { get; private set; } = [];

    public IReadOnlyList<CustomerCabinetQueries.EscrowRow> Escrows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        if (Profile is null)
        {
            return;
        }

        Pilots = await CustomerCabinetQueries.PilotsAsync(db, Profile.Name, cancellationToken);
        Escrows = await CustomerCabinetQueries.EscrowsAsync(db, Profile.Name, cancellationToken);
    }
}
