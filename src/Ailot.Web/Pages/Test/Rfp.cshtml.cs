using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// RFP mode: the task is sent to a list of executors, they answer with commercial proposals, the
/// customer compares the proposals in one screen and accepts one. The money goes through the usual
/// pilot and escrow after the pick.
/// </summary>
public sealed class RfpModel(AilotDbContext db) : PageModel
{
    /// <summary>RFP requests with the invitations and proposals, newest first.</summary>
    public IReadOnlyList<RfpRequest> Requests { get; private set; } = [];

    /// <summary>Executors available for the invitation.</summary>
    public IReadOnlyList<string> Executors { get; private set; } = [];

    /// <summary>Title of a new request.</summary>
    [BindProperty]
    public string NewTitle { get; set; } = string.Empty;

    /// <summary>KPI of a new request.</summary>
    [BindProperty]
    public string NewKpi { get; set; } = string.Empty;

    /// <summary>Customer of a new request.</summary>
    [BindProperty]
    public string NewCustomer { get; set; } = string.Empty;

    /// <summary>Executors invited to a new request.</summary>
    [BindProperty]
    public List<string> InvitedExecutor { get; set; } = [];

    /// <summary>Executor of a new proposal.</summary>
    [BindProperty]
    public string ProposalExecutor { get; set; } = string.Empty;

    /// <summary>Price of a new proposal in rubles.</summary>
    [BindProperty]
    public string ProposalPriceRubles { get; set; } = string.Empty;

    /// <summary>Term of a new proposal in days.</summary>
    [BindProperty]
    public string ProposalDays { get; set; } = string.Empty;

    /// <summary>Comment of a new proposal.</summary>
    [BindProperty]
    public string ProposalComment { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Creates the request and sends it to the chosen executors.</summary>
    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        try
        {
            var request = new RfpRequest(NewTitle, NewKpi, NewCustomer, DateTime.UtcNow);
            request.Send(InvitedExecutor, DateTime.UtcNow);
            db.RfpRequests.Add(request);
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

        return RedirectToPage("/Test/Rfp");
    }

    /// <summary>Adds the commercial proposal of an invited executor.</summary>
    public async Task<IActionResult> OnPostProposeAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var request = await db.RfpRequests
            .Include(item => item.Invites)
            .Include(item => item.Proposals)
            .FirstOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request is null)
        {
            return RedirectToPage("/Test/Rfp");
        }

        if (!long.TryParse(ProposalPriceRubles.Replace(" ", string.Empty), out var rubles)
            || !int.TryParse(ProposalDays, out var days))
        {
            Error = "Проверьте цену и срок КП.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            var proposal = request.AddProposal(ProposalExecutor, rubles * 100, days, ProposalComment, DateTime.UtcNow);
            db.RfpProposals.Add(proposal);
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

        return RedirectToPage("/Test/Rfp");
    }

    /// <summary>Accepts one proposal; the request closes.</summary>
    public async Task<IActionResult> OnPostAcceptAsync(Guid requestId, Guid proposalId, CancellationToken cancellationToken)
    {
        var request = await db.RfpRequests
            .Include(item => item.Invites)
            .Include(item => item.Proposals)
            .FirstOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request is not null)
        {
            try
            {
                request.Accept(proposalId, DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
                await LoadAsync(cancellationToken);
                return Page();
            }
        }

        return RedirectToPage("/Test/Rfp");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Requests = await db.RfpRequests
            .Include(request => request.Invites)
            .Include(request => request.Proposals)
            .OrderBy(request => request.Status)
            .ThenByDescending(request => request.CreatedAtUtc)
            .Take(30)
            .ToListAsync(cancellationToken);
        Executors = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .Select(seller => seller.Name)
            .ToListAsync(cancellationToken);
    }
}
