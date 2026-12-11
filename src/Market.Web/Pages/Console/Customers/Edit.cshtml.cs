using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

[ConsolePermission(ConsolePermissions.CustomersView)]
public class EditModel(ICustomerConsoleService customerConsole, ICustomerJourneyQueries journeyQueries) : PageModel
{
    private static readonly string[] KnownTabs = ["general", "orders", "companies", "journey"];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string CustomerName { get; private set; } = string.Empty;

    public string ActiveTab { get; private set; } = "general";

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? ManualConsentAtUtc { get; private set; }

    public string? ManualConsentBasis { get; private set; }

    public CustomerStatus Status { get; private set; }

    public string? BlockReason { get; private set; }

    public DateTime? BlockedAtUtc { get; private set; }

    public string? DocumentCheckType { get; private set; }

    public DateTime? DocumentCheckAtUtc { get; private set; }

    public string? DocumentCheckByUserName { get; private set; }

    public IReadOnlyList<CustomerConsoleOrder> Orders { get; private set; } = [];

    public IReadOnlyList<CustomerConsoleCompany> Companies { get; private set; } = [];

    public IReadOnlyList<CustomerJourneyEvent> JourneyEvents { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, string? tab, CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        ActiveTab = KnownTabs.Contains(tab) ? tab! : "general";
        ApplyDetails(customer);

        if (ActiveTab == "journey")
        {
            // Полная хронология без фильтра — карточка клиента показывает свежий срез, тонкая
            // настройка (тип/период) осталась экрану «Аналитика → Путь клиента».
            JourneyEvents = await journeyQueries.ForCustomerAsync(id, null, null, null, cancellationToken);
        }

        Input = new InputModel
        {
            Id = customer.Id,
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            Comment = customer.Comment,
            RowVersion = customer.RowVersion,
        };
        return Page();
    }

    [ConsolePermission(ConsolePermissions.CustomersEdit)]
    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        var result = await customerConsole.UpdateAsync(
            Input.Id, Input.Name, Input.Email, Input.Phone, Input.Comment, Input.RowVersion, cancellationToken);

        if (!result.Succeeded)
        {
            Errors = result.Errors;
            IsConflict = result.Conflict;
            CustomerName = Input.Name;

            var current = await customerConsole.GetAsync(Input.Id, cancellationToken);
            if (current is not null)
            {
                ApplyDetails(current);

                if (result.Conflict)
                {
                    // Тот же приём, что CategoryAdminService.UpdateAsync/EditModel: показываем
                    // текущую серверную версию, введённое пользователем не теряется, скрытый
                    // токен обновляется, иначе повторное сохранение конфликтовало бы бесконечно.
                    Input.RowVersion = current.RowVersion;
                    ModelState.Remove("Input.RowVersion");
                }
            }

            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = Input.Id });
    }

    private void ApplyDetails(CustomerConsoleDetails customer)
    {
        CustomerName = customer.Name;
        CreatedAtUtc = customer.CreatedAtUtc;
        ManualConsentAtUtc = customer.ManualConsentAtUtc;
        ManualConsentBasis = customer.ManualConsentBasis;
        Orders = customer.Orders;
        Companies = customer.Companies;
        Status = customer.Status;
        BlockReason = customer.BlockReason;
        BlockedAtUtc = customer.BlockedAtUtc;
        DocumentCheckType = customer.DocumentCheckType;
        DocumentCheckAtUtc = customer.DocumentCheckAtUtc;
        DocumentCheckByUserName = customer.DocumentCheckByUserName;
    }

    public sealed class InputModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? Phone { get; set; }

        public string? Comment { get; set; }

        public uint RowVersion { get; set; }
    }
}
