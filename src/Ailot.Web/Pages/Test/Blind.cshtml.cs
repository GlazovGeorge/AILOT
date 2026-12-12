using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Blind matching: the offer is judged by the cases, the stack and the industry only; the name and the
/// logo of the executor are hidden until the customer shortlists the candidate.
/// </summary>
public sealed class BlindModel(AilotDbContext db) : PageModel
{
    /// <summary>Candidates of the blind matching.</summary>
    public IReadOnlyList<BlindCandidate> Candidates { get; private set; } = [];

    /// <summary>Number of candidates already shortlisted.</summary>
    public int RevealedCount => Candidates.Count(candidate => candidate.IsRevealed);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Shortlists the candidate and reveals its name.</summary>
    public async Task<IActionResult> OnPostShortlistAsync(Guid id, CancellationToken cancellationToken)
    {
        var candidate = await db.BlindCandidates.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (candidate is not null && !candidate.IsRevealed)
        {
            candidate.Shortlist(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Blind");
    }

    /// <summary>Resets the round: every name is hidden again.</summary>
    public async Task<IActionResult> OnPostResetAsync(CancellationToken cancellationToken)
    {
        var candidates = await db.BlindCandidates.ToListAsync(cancellationToken);
        foreach (var candidate in candidates)
        {
            candidate.Reset();
        }

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Blind");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Candidates = await db.BlindCandidates
            .OrderBy(candidate => candidate.Order)
            .ToListAsync(cancellationToken);
    }
}
