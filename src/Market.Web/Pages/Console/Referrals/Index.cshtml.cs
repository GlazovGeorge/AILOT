using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Referrals;

/// <summary>Реферальные программы со статистикой привода — без вознаграждения.</summary>
[ConsolePermission(ConsolePermissions.ReferralsEdit)]
public class IndexModel(IReferralAdminService referrals) : PageModel
{
    public IReadOnlyList<ReferralProgramItem> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Rows = await referrals.ListAsync(cancellationToken);
}
