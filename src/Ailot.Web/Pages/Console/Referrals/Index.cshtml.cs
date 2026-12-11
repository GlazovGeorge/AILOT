using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Referrals;

/// <summary>Реферальные программы со статистикой привода — без вознаграждения.</summary>
[ConsolePermission(ConsolePermissions.ReferralsEdit)]
public class IndexModel(IReferralAdminService referrals) : PageModel
{
    public IReadOnlyList<ReferralProgramItem> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Rows = await referrals.ListAsync(cancellationToken);
}
