using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Companies;

[ConsolePermission(ConsolePermissions.CustomersDelete)]
public class DeleteModel(ICustomerCompanyAdminService companyAdmin) : PageModel
{
    public string CompanyName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    public int CustomerId { get; private set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var company = await companyAdmin.GetAsync(id, cancellationToken);
        if (company is null)
        {
            return NotFound();
        }

        Id = id;
        CompanyName = company.Name;
        CustomerId = company.CustomerId;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var company = await companyAdmin.GetAsync(id, cancellationToken);
        if (company is null)
        {
            return NotFound();
        }

        Id = id;
        CompanyName = company.Name;
        CustomerId = company.CustomerId;

        if (!string.Equals(Confirmation, company.Name, StringComparison.Ordinal))
        {
            Error = "Введённое название не совпадает — удаление отклонено.";
            return Page();
        }

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await companyAdmin.DeleteAsync(id, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        return RedirectToPage("/Console/Customers/Edit", new { id = CustomerId, tab = "companies" });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
