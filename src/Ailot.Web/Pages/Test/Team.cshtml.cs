using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Team assembly: several executors are put together under one task, the lead executor signs the single
/// contract and answers for the result of the whole task to the customer.
/// </summary>
public sealed class TeamModel(AilotDbContext db) : PageModel
{
    /// <summary>Assembled teams with their members.</summary>
    public IReadOnlyList<TeamAssembly> Teams { get; private set; } = [];

    /// <summary>Executors available for the team.</summary>
    public IReadOnlyList<string> Executors { get; private set; } = [];

    /// <summary>Title of the task of a new team.</summary>
    [BindProperty]
    public string NewTaskTitle { get; set; } = string.Empty;

    /// <summary>Lead executor of a new team.</summary>
    [BindProperty]
    public string LeadSeller { get; set; } = string.Empty;

    /// <summary>Executors of a new team besides the lead.</summary>
    [BindProperty]
    public List<string> MemberSeller { get; set; } = [];

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Assembles a new team for the task.</summary>
    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        try
        {
            var team = new TeamAssembly(NewTaskTitle, DateTime.UtcNow);
            var members = MemberSeller
                .Where(name => !string.IsNullOrWhiteSpace(name)
                    && !string.Equals(name, LeadSeller, StringComparison.OrdinalIgnoreCase))
                .Select(name => (SellerName: name, Role: "исполнитель части задачи"))
                .ToList();
            team.Assemble(LeadSeller, members, DateTime.UtcNow);
            db.TeamAssemblies.Add(team);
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

        return RedirectToPage("/Test/Team");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Teams = await db.TeamAssemblies
            .Include(team => team.Members)
            .OrderByDescending(team => team.CreatedAtUtc)
            .Take(30)
            .ToListAsync(cancellationToken);
        Executors = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .Select(seller => seller.Name)
            .ToListAsync(cancellationToken);
    }
}
