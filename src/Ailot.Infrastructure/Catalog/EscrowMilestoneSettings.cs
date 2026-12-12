using Microsoft.Extensions.Configuration;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Escrow milestone plan read from the platform settings (<c>Platform:EscrowMilestones</c>): titles
/// and percentage shares of the held money. The plan is a setting, not a constant: the agreed split
/// of a pilot payment differs between deployments. When the settings have no valid plan (shares do
/// not add up to 100 percent) the default three-step plan is used.
/// </summary>
public static class EscrowMilestoneSettings
{
    /// <summary>Default plan: payment for the start, for the demo and for the confirmed KPI.</summary>
    public static IReadOnlyList<(string Title, int Percent)> Default { get; } =
    [
        ("Старт", 30),
        ("Демо", 30),
        ("KPI", 40),
    ];

    /// <summary>Reads the plan from the settings; falls back to <see cref="Default"/>.</summary>
    public static IReadOnlyList<(string Title, int Percent)> Read(IConfiguration configuration)
    {
        var planned = configuration.GetSection("Platform:EscrowMilestones").GetChildren()
            .Select(s => (Title: s["Title"] ?? string.Empty, Percent: s.GetValue<int>("Percent")))
            .Where(m => m.Title.Length > 0 && m.Percent > 0)
            .ToList();

        return planned.Count > 0 && planned.Sum(m => m.Percent) == 100 ? planned : Default;
    }
}
