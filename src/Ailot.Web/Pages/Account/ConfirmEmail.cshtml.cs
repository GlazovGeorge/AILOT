using Ailot.Application;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Account;

[AllowAnonymous]
public class ConfirmEmailModel(UserManager<ApplicationUser> userManager, IBuyerAccountService buyerAccounts, AilotDbContext db) : PageModel
{
    public bool Confirmed { get; private set; }

    /// <summary>Разный текст успеха: у продавца впереди модерация заявки, у покупателя — нет.</summary>
    public bool IsBuyer { get; private set; }
    public bool HasSavedAnalysis { get; private set; }

    public async Task OnGetAsync(string? userId, string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
        {
            return;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return;
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        Confirmed = result.Succeeded;
        if (!Confirmed)
        {
            return;
        }

        // Продавца и владельца это не касается — привязка к клиентской записи существует
        // только для роли покупателя.
        IsBuyer = await userManager.IsInRoleAsync(user, IdentityRoles.Buyer);
        if (IsBuyer)
        {
            await buyerAccounts.LinkOrCreateCustomerAsync(user.Id, cancellationToken);
            HasSavedAnalysis = await db.BuyerAnalystReports.AnyAsync(report => report.UserId == user.Id, cancellationToken);
        }
    }
}
