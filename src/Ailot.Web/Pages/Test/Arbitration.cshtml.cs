using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Pool of independent arbitrators: the cards with the public statistics, the public rules and the
/// disputes in escrow. A dispute is assigned to an arbitrator and closed by the decision of the
/// arbitrator; the money of the escrow moves according to the verdict.
/// </summary>
public sealed class ArbitrationModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Arbitrator with the state of the row.</summary>
    public sealed record ArbitratorRow(Arbitrator Arbitrator);

    /// <summary>Dispute card for the screen.</summary>
    public sealed record DisputeRow(Escrow Escrow, Arbitrator? Arbitrator, DisputeArbitration? Arbitration);

    /// <summary>Arbitrators of the pool.</summary>
    public IReadOnlyList<Arbitrator> Arbitrators { get; private set; } = [];

    /// <summary>Escrows in dispute with their arbitration state.</summary>
    public IReadOnlyList<DisputeRow> Disputes { get; private set; } = [];

    /// <summary>Public rules of the arbitration.</summary>
    public IReadOnlyList<string> Rules { get; private set; } = [];

    /// <summary>Arbitrator chosen for the assignment.</summary>
    [BindProperty]
    public string SelectedArbitratorId { get; set; } = string.Empty;

    /// <summary>Verdict of the decision.</summary>
    [BindProperty]
    public string Verdict { get; set; } = nameof(ArbitrationVerdict.Customer);

    /// <summary>Comment of the decision.</summary>
    [BindProperty]
    public string Comment { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Assigns the dispute of the escrow to the chosen arbitrator.</summary>
    public async Task<IActionResult> OnPostAssignAsync(Guid escrowId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedArbitratorId, out var arbitratorId))
        {
            Error = "Выберите арбитра.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var escrow = await db.Escrows.FirstOrDefaultAsync(item => item.Id == escrowId, cancellationToken);
        var arbitrator = await db.Arbitrators.FirstOrDefaultAsync(item => item.Id == arbitratorId, cancellationToken);
        if (escrow is null || escrow.Status != EscrowStatus.Dispute || arbitrator is null || !arbitrator.IsAvailable)
        {
            Error = "Спор или арбитр недоступны для назначения.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var exists = await db.DisputeArbitrations.AnyAsync(item => item.EscrowId == escrowId, cancellationToken);
        if (!exists)
        {
            db.DisputeArbitrations.Add(new DisputeArbitration(escrowId, arbitratorId, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Arbitration");
    }

    /// <summary>Closes the dispute by the verdict of the arbitrator and moves the money.</summary>
    public async Task<IActionResult> OnPostDecideAsync(Guid id, CancellationToken cancellationToken)
    {
        var dispute = await db.DisputeArbitrations.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (dispute is null || dispute.Status == DisputeArbitrationStatus.Decided)
        {
            return RedirectToPage("/Test/Arbitration");
        }

        if (!Enum.TryParse<ArbitrationVerdict>(Verdict, ignoreCase: true, out var verdict))
        {
            verdict = ArbitrationVerdict.Customer;
        }

        try
        {
            var now = DateTime.UtcNow;
            var comment = string.IsNullOrWhiteSpace(Comment) ? "Решение вынесено по материалам спора." : Comment;
            dispute.Decide(verdict, comment, now);
            var arbitrator = await db.Arbitrators.FirstOrDefaultAsync(item => item.Id == dispute.ArbitratorId, cancellationToken);
            arbitrator?.RegisterDecision(verdict);

            var escrow = await db.Escrows.FirstOrDefaultAsync(item => item.Id == dispute.EscrowId, cancellationToken);
            if (escrow is not null && escrow.Status == EscrowStatus.Dispute)
            {
                if (verdict == ArbitrationVerdict.Customer)
                {
                    escrow.Refund(now);
                }
                else
                {
                    var percent = configuration.GetValue("Platform:CommissionPercent", 3);
                    escrow.Pay(escrow.AmountKopecks * percent / 100, now);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Arbitration");
    }

    /// <summary>Human label of a dispute state.</summary>
    public static string StatusLabel(DisputeArbitration? arbitration) => arbitration?.Status switch
    {
        DisputeArbitrationStatus.Decided => "решён",
        DisputeArbitrationStatus.Assigned => "назначен арбитру",
        _ => "не назначен",
    };

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Rules = configuration.GetSection("Platform:ArbitrationRules").GetChildren()
            .Select(section => section.Value ?? string.Empty)
            .Where(rule => rule.Length > 0)
            .ToList();
        Arbitrators = await db.Arbitrators
            .OrderByDescending(arbitrator => arbitrator.CasesHandled)
            .ToListAsync(cancellationToken);

        var disputed = await db.Escrows
            .Where(escrow => escrow.Status == EscrowStatus.Dispute)
            .OrderBy(escrow => escrow.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var arbitrations = await db.DisputeArbitrations.ToListAsync(cancellationToken);
        var byEscrow = arbitrations.ToDictionary(arbitration => arbitration.EscrowId);
        var byId = Arbitrators.ToDictionary(arbitrator => arbitrator.Id);
        Disputes = disputed
            .Select(escrow =>
            {
                var arbitration = byEscrow.GetValueOrDefault(escrow.Id);
                var arbitrator = arbitration is null ? null : byId.GetValueOrDefault(arbitration.ArbitratorId);
                return new DisputeRow(escrow, arbitrator, arbitration);
            })
            .ToList();
    }
}
