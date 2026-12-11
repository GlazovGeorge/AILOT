using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Analytics.Journey;

[ConsolePermission(ConsolePermissions.CustomersView)]
public class DetailsModel(ICustomerConsoleService customerConsole, ICustomerJourneyQueries journeyQueries) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public string CustomerName { get; private set; } = string.Empty;

    public IReadOnlyList<CustomerJourneyEvent> Events { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public CustomerJourneyEventType[]? Types { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(Id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        CustomerName = customer.Name;
        Events = await journeyQueries.ForCustomerAsync(Id, DateFrom, DateTo, Types, cancellationToken);
        return Page();
    }
}
