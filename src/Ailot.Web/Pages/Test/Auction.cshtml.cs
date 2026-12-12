using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Reverse auction of tasks: the customer publishes the task, the executors offer the price and the
/// term, the customer picks one bid and the history stays public. The money does not move here: after
/// the pick the deal goes through the usual pilot and escrow.
/// </summary>
public sealed class AuctionModel(AilotDbContext db, ISettingsStore settingsStore) : PageModel
{
    /// <summary>Auctions with their bids, newest first.</summary>
    public IReadOnlyList<ReverseAuction> Auctions { get; private set; } = [];

    /// <summary>Executors available for the bids.</summary>
    public IReadOnlyList<string> Executors { get; private set; } = [];

    /// <summary>Title of a new task.</summary>
    [BindProperty]
    public string NewTitle { get; set; } = string.Empty;

    /// <summary>KPI of a new task.</summary>
    [BindProperty]
    public string NewKpi { get; set; } = string.Empty;

    /// <summary>Customer of a new task.</summary>
    [BindProperty]
    public string NewCustomer { get; set; } = string.Empty;

    /// <summary>Executor of a new bid.</summary>
    [BindProperty]
    public string BidExecutor { get; set; } = string.Empty;

    /// <summary>Price of a new bid in rubles.</summary>
    [BindProperty]
    public string BidPriceRubles { get; set; } = string.Empty;

    /// <summary>Term of a new bid in days.</summary>
    [BindProperty]
    public string BidDays { get; set; } = string.Empty;

    /// <summary>Comment of a new bid.</summary>
    [BindProperty]
    public string BidComment { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>True when the auction mechanics is switched off by the platform feature flag.</summary>
    public bool AuctionDisabledByFlag { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Publishes a new task for the bids.</summary>
    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        try
        {
            db.ReverseAuctions.Add(new ReverseAuction(NewTitle, NewKpi, NewCustomer, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Auction");
    }

    /// <summary>Adds a bid of an executor to the open auction.</summary>
    public async Task<IActionResult> OnPostBidAsync(Guid auctionId, CancellationToken cancellationToken)
    {
        var auction = await db.ReverseAuctions
            .Include(item => item.Bids)
            .FirstOrDefaultAsync(item => item.Id == auctionId, cancellationToken);
        if (auction is null)
        {
            return RedirectToPage("/Test/Auction");
        }

        if (!long.TryParse(BidPriceRubles.Replace(" ", string.Empty), out var rubles)
            || !int.TryParse(BidDays, out var days))
        {
            Error = "Проверьте цену и срок ставки.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            var bid = auction.AddBid(BidExecutor, rubles * 100, days, BidComment, DateTime.UtcNow);
            db.AuctionBids.Add(bid);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }
        catch (InvalidOperationException error)
        {
            Error = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Auction");
    }

    /// <summary>The customer picks the bid; the auction closes and the history stays.</summary>
    public async Task<IActionResult> OnPostSelectAsync(Guid auctionId, Guid bidId, CancellationToken cancellationToken)
    {
        var auction = await db.ReverseAuctions
            .Include(item => item.Bids)
            .FirstOrDefaultAsync(item => item.Id == auctionId, cancellationToken);
        if (auction is not null)
        {
            try
            {
                auction.Select(bidId, DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
                await LoadAsync(cancellationToken);
                return Page();
            }
        }

        return RedirectToPage("/Test/Auction");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Auctions = await db.ReverseAuctions
            .Include(auction => auction.Bids)
            .OrderBy(auction => auction.Status)
            .ThenByDescending(auction => auction.CreatedAtUtc)
            .Take(30)
            .ToListAsync(cancellationToken);
        Executors = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .Select(seller => seller.Name)
            .ToListAsync(cancellationToken);

        var auctionFlag = await settingsStore.GetAsync("feature:auction", cancellationToken);
        if (string.Equals(auctionFlag, "false", StringComparison.OrdinalIgnoreCase))
        {
            Auctions = [];
            AuctionDisabledByFlag = true;
        }
    }
}
