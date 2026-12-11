using System.Security.Claims;
using Market.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Products;

public class ParametersModel(IProductParameterAdminService parameterAdmin) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? EditId { get; set; }

    [BindProperty]
    public CreateInputModel CreateInput { get; set; } = new();

    [BindProperty]
    public EditInputModel EditInput { get; set; } = new();

    public ProductParametersView View { get; private set; } = new(0, string.Empty, [], []);

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var view = await parameterAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (view is null)
        {
            return NotFound();
        }

        View = view;

        var editing = EditId is { } editId ? view.Parameters.FirstOrDefault(p => p.Id == editId) : null;
        if (editing is not null)
        {
            EditInput = new EditInputModel { Id = editing.Id, Value = editing.Value, RowVersion = editing.RowVersion };
        }
        else
        {
            EditId = null;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        var result = await parameterAdmin.CreateAsync(
            CurrentUserId, Id, CreateInput.CharacteristicId ?? 0, CreateInput.Value ?? string.Empty, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        var result = await parameterAdmin.UpdateAsync(
            CurrentUserId, Id, EditInput.Id, EditInput.Value ?? string.Empty, EditInput.RowVersion, cancellationToken);

        if (result.Outcome is ProductParameterOutcome.ValidationFailed or ProductParameterOutcome.Conflict)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage(new { id = Id, editId = EditInput.Id });
        }

        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int parameterId, CancellationToken cancellationToken)
    {
        var result = await parameterAdmin.DeleteAsync(CurrentUserId, Id, parameterId, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int parameterId, CancellationToken cancellationToken)
    {
        var result = await parameterAdmin.MoveUpAsync(CurrentUserId, Id, parameterId, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int parameterId, CancellationToken cancellationToken)
    {
        var result = await parameterAdmin.MoveDownAsync(CurrentUserId, Id, parameterId, cancellationToken);
        return ApplyResult(result);
    }

    private IActionResult ApplyResult(ProductParameterOperationResult result)
    {
        if (result.Outcome == ProductParameterOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductParameterOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class CreateInputModel
    {
        public int? CharacteristicId { get; set; }

        public string? Value { get; set; }
    }

    public sealed class EditInputModel
    {
        public int Id { get; set; }

        public string? Value { get; set; }

        public uint RowVersion { get; set; }
    }
}
