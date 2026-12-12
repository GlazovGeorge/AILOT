using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Implementation playbooks of the platform: stage templates with the roles and artifacts of a rollout.
/// A new pilot can be started straight from a playbook; the pilot keeps the code of the template.
/// </summary>
public sealed class PlaybookModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>One stage of a playbook.</summary>
    public sealed record Stage(string Name, string Role, string Artifacts, string Risk);

    /// <summary>Playbook template: code, title, description and its stages.</summary>
    public sealed record Template(string Code, string Title, string Description, IReadOnlyList<Stage> Stages);

    /// <summary>Playbooks from the platform settings.</summary>
    public IReadOnlyList<Template> Playbooks { get; private set; } = [];

    /// <summary>Pilot shown as the context, if any.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>Playbook the context pilot was started from, if any.</summary>
    public Template? AppliedPlaybook { get; private set; }

    /// <summary>Sellers (executors) available for a new pilot.</summary>
    public IReadOnlyList<(int Id, string Name)> Sellers { get; private set; } = [];

    /// <summary>Title of a new pilot.</summary>
    [BindProperty]
    public string NewTitle { get; set; } = string.Empty;

    /// <summary>Agreed KPI of a new pilot.</summary>
    [BindProperty]
    public string NewKpi { get; set; } = string.Empty;

    /// <summary>Playbook code chosen for a new pilot.</summary>
    [BindProperty]
    public string SelectedPlaybook { get; set; } = string.Empty;

    /// <summary>Seller chosen as the executor of a new pilot.</summary>
    [BindProperty]
    public string? SelectedSellerId { get; set; }

    public async Task OnGetAsync(Guid? pilotId, CancellationToken cancellationToken)
    {
        Playbooks = LoadPlaybooks();
        Sellers = await db.Sellers
            .OrderBy(seller => seller.Name)
            .Select(seller => new ValueTuple<int, string>(seller.Id, seller.Name))
            .ToListAsync(cancellationToken);
        Pilot = pilotId is { } requested
            ? await db.Pilots.FirstOrDefaultAsync(pilot => pilot.Id == requested, cancellationToken)
            : await db.Pilots
                .Where(pilot => pilot.Status == PilotStatus.Running)
                .OrderByDescending(pilot => pilot.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

        if (Pilot?.PlaybookCode is { } code)
        {
            AppliedPlaybook = Playbooks.FirstOrDefault(template => template.Code == code);
        }
    }

    /// <summary>Starts a new draft pilot from the chosen playbook.</summary>
    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        var title = NewTitle.Trim();
        var kpi = NewKpi.Trim();
        var template = LoadPlaybooks().FirstOrDefault(candidate => candidate.Code == SelectedPlaybook);
        if (title.Length == 0 || kpi.Length == 0 || template is null)
        {
            return RedirectToPage("/Test/Playbook");
        }

        string? executorUserId = null;
        if (int.TryParse(SelectedSellerId, out var sellerId))
        {
            executorUserId = await db.Sellers
                .Where(seller => seller.Id == sellerId)
                .Select(seller => seller.UserId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        executorUserId ??= await db.Users.Select(user => user.Id).FirstOrDefaultAsync(cancellationToken);
        if (executorUserId is null)
        {
            return RedirectToPage("/Test/Playbook");
        }

        var now = DateTime.UtcNow;
        var pilot = new Pilot(title, kpi, executorUserId, now);
        pilot.ApplyPlaybook(template.Code, now);
        db.Pilots.Add(pilot);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage("/Test/Pilot", new { pilotId = pilot.Id });
    }

    private IReadOnlyList<Template> LoadPlaybooks() =>
        configuration.GetSection("Platform:Playbooks").GetChildren()
            .Select(section => new Template(
                section["Code"] ?? string.Empty,
                section["Title"] ?? string.Empty,
                section["Description"] ?? string.Empty,
                section.GetSection("Stages").GetChildren()
                    .Select(stage => new Stage(
                        stage["Name"] ?? string.Empty,
                        stage["Role"] ?? string.Empty,
                        stage["Artifacts"] ?? string.Empty,
                        stage["Risk"] ?? string.Empty))
                    .Where(stage => stage.Name.Length > 0)
                    .ToList()))
            .Where(template => template.Code.Length > 0 && template.Title.Length > 0 && template.Stages.Count > 0)
            .ToList();
}
