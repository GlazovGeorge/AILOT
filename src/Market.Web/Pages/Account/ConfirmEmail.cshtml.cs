using Market.Application;
using Market.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Account;

[AllowAnonymous]
public class ConfirmEmailModel(UserManager<ApplicationUser> userManager, IBuyerAccountService buyerAccounts) : PageModel
{
    public bool Confirmed { get; private set; }

    /// <summary>Разный текст успеха: у продавца впереди модерация заявки, у покупателя — нет.</summary>
    public bool IsBuyer { get; private set; }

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
        }
    }
}
