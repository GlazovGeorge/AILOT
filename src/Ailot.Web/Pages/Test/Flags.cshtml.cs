using Ailot.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Feature flags of the platform: the mechanics of the prototype can be switched on and off without a
/// restart. The flag values are platform settings stored in the database; the defaults live in the
/// configuration, so a missing setting falls back to the shipped default.
/// </summary>
public sealed class FlagsModel(ISettingsStore settingsStore, IConfiguration configuration) : PageModel
{
    /// <summary>One feature flag with its effective value.</summary>
    public sealed record Flag(string Code, string Title, string Description, bool Enabled);

    /// <summary>Flags of the platform.</summary>
    public IReadOnlyList<Flag> Flags { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Switches the flag on or off: the next request sees the new value.</summary>
    public async Task<IActionResult> OnPostToggleAsync(string code, bool enabled, CancellationToken cancellationToken)
    {
        var known = configuration.GetSection("Platform:FeatureFlags").GetChildren()
            .Any(section => string.Equals(section["Code"], code, StringComparison.OrdinalIgnoreCase));
        if (known)
        {
            await settingsStore.SetAsync($"feature:{code}", enabled ? "true" : "false", null, cancellationToken);
        }

        return RedirectToPage("/Test/Flags");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var flags = new List<Flag>();
        foreach (var section in configuration.GetSection("Platform:FeatureFlags").GetChildren())
        {
            var code = section["Code"] ?? string.Empty;
            if (code.Length == 0)
            {
                continue;
            }

            var stored = await settingsStore.GetAsync($"feature:{code}", cancellationToken);
            var enabled = stored is null
                ? !string.Equals(section["Default"], "false", StringComparison.OrdinalIgnoreCase)
                : string.Equals(stored, "true", StringComparison.OrdinalIgnoreCase);
            flags.Add(new Flag(
                code,
                section["Title"] ?? code,
                section["Description"] ?? string.Empty,
                enabled));
        }

        Flags = flags;
    }
}
