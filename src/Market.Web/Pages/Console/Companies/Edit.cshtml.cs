using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Companies;

[ConsolePermission(ConsolePermissions.CustomersEdit)]
public class EditModel(ICustomerCompanyAdminService companyAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string CompanyName { get; private set; } = string.Empty;

    public int CustomerId { get; private set; }

    public string CustomerName { get; private set; } = string.Empty;

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var company = await companyAdmin.GetAsync(id, cancellationToken);
        if (company is null)
        {
            return NotFound();
        }

        ApplyDetails(company);
        Input = new InputModel
        {
            Id = company.Id,
            Name = company.Name,
            Inn = company.Inn,
            RowVersion = company.RowVersion,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        var result = await companyAdmin.UpdateAsync(Input.Id, Input.Name, Input.Inn, Input.RowVersion, cancellationToken);

        if (!result.Succeeded)
        {
            Errors = result.Errors;
            IsConflict = result.Conflict;
            CompanyName = Input.Name;

            var current = await companyAdmin.GetAsync(Input.Id, cancellationToken);
            if (current is not null)
            {
                ApplyDetails(current);

                if (result.Conflict)
                {
                    Input.RowVersion = current.RowVersion;
                    ModelState.Remove("Input.RowVersion");
                }
            }

            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("/Console/Customers/Edit", new { id = CustomerId, tab = "companies" })
            : RedirectToPage("./Edit", new { id = Input.Id });
    }

    private void ApplyDetails(CustomerCompanyAdminItem company)
    {
        CompanyName = company.Name;
        CustomerId = company.CustomerId;
        CustomerName = company.CustomerName;
    }

    public sealed class InputModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Inn { get; set; } = string.Empty;

        public uint RowVersion { get; set; }
    }
}
