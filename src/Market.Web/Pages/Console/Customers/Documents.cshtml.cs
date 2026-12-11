using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

/// <summary>
/// Отметка проверки документов клиента — тип документа; момент и автор ставятся сервером.
/// Файлы не принимаются: это отметка о проверке, а не архив документов.
/// </summary>
[ConsolePermission(ConsolePermissions.CustomersEdit)]
public class DocumentsModel(ICustomerConsoleService customerConsole) : PageModel
{
    public string CustomerName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    public string? CurrentType { get; private set; }

    public DateTime? CurrentAtUtc { get; private set; }

    public string? CurrentByUserName { get; private set; }

    [BindProperty]
    public string DocumentType { get; set; } = string.Empty;

    [BindProperty]
    public uint RowVersion { get; set; }

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        Apply(customer);
        RowVersion = customer.RowVersion;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        Apply(customer);

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await customerConsole.MarkDocumentsCheckedAsync(
            id, DocumentType, RowVersion, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            if (result.Conflict)
            {
                RowVersion = customer.RowVersion;
                ModelState.Remove(nameof(RowVersion));
            }

            return Page();
        }

        return RedirectToPage("./Edit", new { id });
    }

    private void Apply(CustomerConsoleDetails customer)
    {
        Id = customer.Id;
        CustomerName = customer.Name;
        CurrentType = customer.DocumentCheckType;
        CurrentAtUtc = customer.DocumentCheckAtUtc;
        CurrentByUserName = customer.DocumentCheckByUserName;
    }
}
