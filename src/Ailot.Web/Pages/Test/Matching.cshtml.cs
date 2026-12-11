using Ailot.Application;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Matching screen: real executors and their real catalog/pilot numbers.</summary>
public sealed class MatchingModel(ISellerQueries sellers, IPilotQueries pilots) : PageModel
{
    /// <summary>Active executors with their published solution counts.</summary>
    public IReadOnlyList<SellerSummary> Sellers { get; private set; } = [];

    /// <summary>All pilots of the platform, to count confirmed results per executor.</summary>
    public IReadOnlyList<ConsolePilotItem> Pilots { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Sellers = await sellers.GetActiveSellersAsync(cancellationToken);
        Pilots = await pilots.ListAllAsync(cancellationToken);
    }

    /// <summary>Confirmed pilots of the executor's account.</summary>
    public int ConfirmedPilots(string? executorUserId) =>
        Pilots.Count(p => p.ExecutorUserId == executorUserId && p.Status == "Результат подтверждён");

    /// <summary>All pilots of the executor's account.</summary>
    public int TotalPilots(string? executorUserId) =>
        Pilots.Count(p => p.ExecutorUserId == executorUserId);

    /// <summary>Two-letter avatar caption.</summary>
    public static string Initials(string name) =>
        name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
}
