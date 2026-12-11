using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Companies;

[ConsolePermission(ConsolePermissions.CustomersEdit)]
public class NewModel(ICustomerCompanyAdminService companyAdmin) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? CustomerId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? CustomerSearch { get; set; }

    public string? CustomerName { get; private set; }

    public IReadOnlyList<CustomerSearchOption> CustomerOptions { get; private set; } = [];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (CustomerId is { } id)
        {
            var option = await companyAdmin.GetCustomerOptionAsync(id, cancellationToken);
            CustomerName = option?.Name;
        }
        else if (!string.IsNullOrWhiteSpace(CustomerSearch))
        {
            CustomerOptions = await companyAdmin.SearchCustomersAsync(CustomerSearch, cancellationToken);
        }
    }

    public async Task<IActionResult> OnPostAsync(string action, int customerId, CancellationToken cancellationToken)
    {
        CustomerId = customerId;
        var option = await companyAdmin.GetCustomerOptionAsync(customerId, cancellationToken);
        CustomerName = option?.Name;

        var result = await companyAdmin.CreateAsync(customerId, Input.Name, Input.Inn, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        // Юрлицо всегда живёт при карточке клиента — «Сохранить и закрыть» возвращает туда,
        // на вкладку «Юрлица» (тот же путь для добавления с самой этой вкладки и для отдельного
        // «Добавить юрлицо» из общего списка — карточка требует первое, второму это не мешает).
        return action == "save-close"
            ? RedirectToPage("/Console/Customers/Edit", new { id = customerId, tab = "companies" })
            : RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;

        public string Inn { get; set; } = string.Empty;
    }
}
