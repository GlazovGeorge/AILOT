using System.Security.Claims;
using Ailot.Application;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet;

/// <summary>
/// Точка входа кабинета: <c>/cabinet</c> разводит вошедшего по роли — сотрудник консоли уходит
/// в <c>/console</c>, действующий продавец видит обзор разработчика, покупатель — кабинет заказчика,
/// продавец без действующего статуса — страницу состояния заявки. Гость до страницы не доходит:
/// папка <c>/Cabinet</c> требует входа и доставляет его на страницу входа.
/// </summary>
public class IndexModel(
    IAuthorizationService authorization,
    IConsoleAccess consoleAccess,
    ISellerDashboardQueries dashboardQueries,
    ISellerOrderService sellerOrders,
    IReviewService reviews,
    IPilotQueries pilots,
    AilotDbContext db) : PageModel
{
    private const int RecentCount = 5;

    public SellerDashboard Dashboard { get; private set; } =
        new(NewOrders: 0, AcceptedOrders: 0, ActiveProducts: 0, HiddenByOwnerProducts: 0, PendingReviews: 0, ProductsWithoutPhoto: 0);

    public CabinetOverviewQueries.DeveloperSummary? Summary { get; private set; }

    public IReadOnlyList<SellerOrderItem> RecentOrders { get; private set; } = [];

    public IReadOnlyList<ReviewConsoleItem> RecentReviews { get; private set; } = [];

    public IReadOnlyList<PilotListItem> RecentPilots { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Challenge();
        }

        // Сотрудник консоли (включая владельца) работает в /console: кабинет — место участников
        // площадки, а не команды.
        if (await consoleAccess.IsConsoleUserAsync(userId, cancellationToken))
        {
            return LocalRedirect("/console");
        }

        // Политика ActiveSeller, а не одна роль: продавец в Pending/Blocked в кабинет не попадает.
        if ((await authorization.AuthorizeAsync(User, "ActiveSeller")).Succeeded)
        {
            await LoadDeveloperOverviewAsync(userId, cancellationToken);
            return Page();
        }

        if (User.IsInRole(IdentityRoles.Buyer))
        {
            return LocalRedirect("/cabinet/customer");
        }

        if (User.IsInRole(IdentityRoles.Seller))
        {
            return LocalRedirect("/Account/Pending");
        }

        return LocalRedirect("/");
    }

    private async Task LoadDeveloperOverviewAsync(string userId, CancellationToken cancellationToken)
    {
        Dashboard = await dashboardQueries.GetAsync(userId, cancellationToken) ?? Dashboard;
        Summary = await CabinetOverviewQueries.LoadAsync(db, userId, cancellationToken);

        RecentOrders = (await sellerOrders.ListAsync(userId, null, 1, cancellationToken)).Items
            .Take(RecentCount)
            .ToList();
        RecentReviews = (await reviews.ListForSellerAsync(userId, 1, cancellationToken)).Items
            .Take(RecentCount)
            .ToList();
        RecentPilots = (await pilots.ListAsync(userId, cancellationToken))
            .Take(RecentCount)
            .ToList();
    }

    private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}
