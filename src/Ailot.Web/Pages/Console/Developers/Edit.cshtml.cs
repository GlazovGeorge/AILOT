using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Developers;

/// <summary>
/// Правка профиля разработчика консолью: название, описание, отрасли, стек и условия. Адрес
/// страницы и учётная запись здесь не меняются — смена адреса ломает внешние ссылки, а перенос
/// входа — отдельное решение, которого у площадки пока нет. Состояние и проверка правятся
/// кнопками ниже формы и уходят на обработчики карточки — один код действий на два экрана.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersManage)]
public class EditModel(ISellerAdminService sellerAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public uint RowVersion { get; set; }

    public SellerConsoleProfile? Seller { get; private set; }

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Seller = await sellerAdmin.GetProfileAsync(id, cancellationToken);
        if (Seller is null)
        {
            return NotFound();
        }

        Input = new InputModel
        {
            Name = Seller.Name,
            Description = Seller.Description,
            Industries = Seller.Industries,
            Stack = Seller.Stack,
            PaymentTerms = Seller.PaymentTerms,
            DeliveryTerms = Seller.DeliveryTerms,
        };
        RowVersion = Seller.RowVersion;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, string? action, CancellationToken cancellationToken)
    {
        Seller = await sellerAdmin.GetProfileAsync(id, cancellationToken);
        if (Seller is null)
        {
            return NotFound();
        }

        var result = await sellerAdmin.UpdateAsync(
            id,
            new SellerUpdateInput(
                Input.Name ?? string.Empty, Input.Description ?? string.Empty, Input.Industries, Input.Stack,
                Input.PaymentTerms ?? string.Empty, Input.DeliveryTerms ?? string.Empty),
            RowVersion, CurrentUserId, ActingUserName, cancellationToken);

        if (result.Outcome == SellerConsoleOperationOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == SellerConsoleOperationOutcome.Conflict)
        {
            IsConflict = true;
            Seller = await sellerAdmin.GetProfileAsync(id, cancellationToken);
            if (Seller is null)
            {
                return NotFound();
            }

            RowVersion = Seller.RowVersion;
            return Page();
        }

        if (result.Outcome != SellerConsoleOperationOutcome.Success)
        {
            Errors = result.Errors;
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Details", new { id })
            : RedirectToPage("./Edit", new { id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Industries { get; set; }

        public string? Stack { get; set; }

        public string? PaymentTerms { get; set; }

        public string? DeliveryTerms { get; set; }
    }
}
