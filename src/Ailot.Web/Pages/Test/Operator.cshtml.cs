using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Regional operators of the platform: each partner has its own region, its own role rights and its own
/// deal funnel. The screen shows the funnel of the chosen operator only — the deals of other operators
/// are hidden, as the limited role requires.
/// </summary>
public sealed class OperatorModel(AilotDbContext db) : PageModel
{
    /// <summary>Operators of the platform.</summary>
    public IReadOnlyList<RegionalOperator> Operators { get; private set; } = [];

    /// <summary>Chosen operator, if any.</summary>
    public RegionalOperator? Current { get; private set; }

    /// <summary>Deals of the chosen operator funnel.</summary>
    public IReadOnlyList<OperatorDeal> Deals { get; private set; } = [];

    /// <summary>Number of deals of the other operators, hidden from this one.</summary>
    public int HiddenDeals { get; private set; }

    /// <summary>Total amount of the visible funnel, kopecks.</summary>
    public long VisibleAmountKopecks => Deals.Sum(deal => deal.AmountKopecks);

    public async Task OnGetAsync(Guid? operatorId, CancellationToken cancellationToken)
    {
        Operators = await db.RegionalOperators
            .OrderBy(operatorItem => operatorItem.Name)
            .ToListAsync(cancellationToken);
        Current = operatorId is { } requested
            ? Operators.FirstOrDefault(operatorItem => operatorItem.Id == requested)
            : Operators.FirstOrDefault();
        if (Current is null)
        {
            return;
        }

        Deals = await db.OperatorDeals
            .Where(deal => deal.OperatorId == Current.Id)
            .OrderByDescending(deal => deal.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        HiddenDeals = await db.OperatorDeals.CountAsync(deal => deal.OperatorId != Current.Id, cancellationToken);
    }
}
