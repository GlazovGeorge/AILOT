using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Pilots;

/// <summary>
/// Карточка пилота заказчика. Чужой пилот неотличим от несуществующего: выборка из
/// <see cref="CustomerCabinetQueries"/> берёт только пилоты, привязанные к клиентской записи
/// заказчика напрямую (<c>Pilot.CustomerId</c>) или через его эскроу (<c>Escrow.CustomerId</c>).
/// </summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class DetailsModel(
    IBuyerAccountService buyerAccounts,
    AilotDbContext db) : CustomerCabinetPageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    public CustomerCabinetQueries.PilotDetails? Details { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        Details = await CustomerCabinetQueries.PilotDetailsAsync(db, profile.Id, Id, cancellationToken);
        return Details is null ? NotFound() : Page();
    }
}
