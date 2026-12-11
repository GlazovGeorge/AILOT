using System.Security.Claims;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Market.Web.Pages.Account;

public class PendingModel(MarketDbContext db) : PageModel
{
    public SellerState? State { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null)
        {
            return;
        }

        State = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => (SellerState?)s.State)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
