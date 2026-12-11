using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Analytics.Journey;

[ConsolePermission(ConsolePermissions.CustomersView)]
public class IndexModel(ICustomerJourneyQueries journeyQueries) : PageModel
{
    public Paged<CustomerJourneySummary> Rows { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await journeyQueries.ListCustomersAsync(Math.Max(1, PageNumber), cancellationToken);
    }
}
