using Ailot.Application;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Operator console: aggregate pilots and confirmed cases from the database.</summary>
public sealed class ConsoleModel(IPilotQueries pilots) : PageModel
{
    /// <summary>All pilots of the platform.</summary>
    public IReadOnlyList<ConsolePilotItem> Pilots { get; private set; } = [];

    /// <summary>All confirmed cases of the platform.</summary>
    public IReadOnlyList<ConsoleCaseItem> Cases { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Pilots = await pilots.ListAllAsync(cancellationToken);
        Cases = await pilots.ListAllCasesAsync(cancellationToken);
    }

    /// <summary>Pill modifier for a pilot status label.</summary>
    public static string StatusCss(string status) => status switch
    {
        "Результат подтверждён" => "sys-st-ok",
        "Пилот идёт" => "sys-st-run",
        _ => "sys-st-gray"
    };

    /// <summary>Short executor id caption.</summary>
    public static string ShortId(string value) => value.Length > 8 ? value[..8] : value;
}
