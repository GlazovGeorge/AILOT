using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Documents;

/// <summary>Документы пилотных сделок заказчика — только по сделкам его клиентской записи.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class IndexModel(
    IBuyerAccountService buyerAccounts,
    AilotDbContext db) : CustomerCabinetPageModel
{
    public BuyerProfile? Profile { get; private set; }

    public IReadOnlyList<CustomerCabinetQueries.DocumentRow> Documents { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        if (Profile is null)
        {
            return;
        }

        Documents = await CustomerCabinetQueries.DocumentsAsync(db, Profile.Name, cancellationToken);
    }
}
