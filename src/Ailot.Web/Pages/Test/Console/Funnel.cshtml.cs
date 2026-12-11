using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test.Console;

/// <summary>Funnel counters read from the platform database.</summary>
public sealed class FunnelModel(AilotDbContext db) : PageModel
{
    public int Analyses { get; private set; }

    public int Drafts { get; private set; }

    public int Pilots { get; private set; }

    public int ConfirmedCases { get; private set; }

    public int Sellers { get; private set; }

    public int Products { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Analyses = await db.CompanyAnalyses.CountAsync(cancellationToken);
        Drafts = await db.TaskDrafts.CountAsync(cancellationToken);
        Pilots = await db.Pilots.CountAsync(cancellationToken);
        ConfirmedCases = await db.ConfirmedCases.CountAsync(cancellationToken);
        Sellers = await db.Sellers.CountAsync(s => s.State == SellerState.Active, cancellationToken);
        Products = await db.Products.CountAsync(p => p.IsActive, cancellationToken);
    }
}
