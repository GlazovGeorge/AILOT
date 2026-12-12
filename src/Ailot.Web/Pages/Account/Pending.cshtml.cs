using System.Security.Claims;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Account;

public class PendingModel(AilotDbContext db) : PageModel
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
