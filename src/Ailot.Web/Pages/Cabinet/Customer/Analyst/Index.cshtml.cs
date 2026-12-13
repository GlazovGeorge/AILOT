using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Ailot.Web.Analyst;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Cabinet.Customer.Analyst;

public sealed class IndexModel(AilotDbContext db) : CustomerCabinetPageModel
{
    public IReadOnlyList<AnalystReportStore.StoredReport> Reports { get; private set; } = [];
    public bool HasBonus => User.HasClaim(RegistrationBonus.ClaimType, "true");

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var reports = await db.BuyerAnalystReports.AsNoTracking().Where(report => report.UserId == CurrentUserId)
            .OrderByDescending(report => report.CreatedAtUtc).Take(50).ToListAsync(cancellationToken);
        Reports = reports.Select(AnalystReportStore.Read).OfType<AnalystReportStore.StoredReport>().ToList();
    }
}
