using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>Public library of confirmed cases: reputation built from facts, not reviews.</summary>
public sealed class CasesModel(AilotDbContext db) : PageModel
{
    /// <summary>Confirmed cases, newest first.</summary>
    public IReadOnlyList<ConfirmedCase> Cases { get; private set; } = [];

    /// <summary>Published reports by the identifier of their confirmed case.</summary>
    public IReadOnlyDictionary<Guid, PilotReport> ReportsByCase { get; private set; } = new Dictionary<Guid, PilotReport>();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Cases = await db.ConfirmedCases
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        var reports = await db.PilotReports
            .Where(report => report.ConfirmedCaseId != null)
            .ToListAsync(cancellationToken);
        ReportsByCase = reports
            .Where(report => report.ConfirmedCaseId is not null)
            .ToDictionary(report => report.ConfirmedCaseId!.Value);
    }
}
