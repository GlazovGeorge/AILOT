using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Market.Web.Options;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Categories;

[ConsolePermission(ConsolePermissions.CategoriesEdit)]
public class EditModel(ICategoryAdminService categoryAdmin, IOptionsSnapshot<SiteOptions> site) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public SeoInputModel Seo { get; set; } = new();

    public string CategoryName { get; private set; } = string.Empty;

    public string ActiveTab { get; private set; } = "general";

    public SeoSnippetViewModel? SeoPreview { get; private set; }

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public IReadOnlyList<CategoryTreeBuilder.Node> ParentOptions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, string? tab, CancellationToken cancellationToken)
    {
        var category = await categoryAdmin.GetAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        ActiveTab = tab == "seo" ? "seo" : "general";
        Apply(category);
        Input = new InputModel
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            DisplayOrder = category.DisplayOrder,
            ParentId = category.ParentId,
            RowVersion = category.RowVersion,
        };
        Seo = new SeoInputModel
        {
            Id = category.Id,
            Title = category.SeoTitle,
            H1 = category.SeoH1,
            Description = category.SeoDescription,
            RowVersion = category.RowVersion,
        };
        await LoadParentOptionsAsync(id, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSeoAsync(CancellationToken cancellationToken)
    {
        ActiveTab = "seo";
        var result = await categoryAdmin.UpdateSeoAsync(
            Seo.Id, new SeoInput(Seo.Title, Seo.H1, Seo.Description), Seo.RowVersion, CurrentUserId,
            User.Identity?.Name ?? CurrentUserId, cancellationToken);
        if (result.Succeeded)
        {
            return RedirectToPage("./Edit", new { id = Seo.Id, tab = "seo" });
        }

        Errors = result.Errors;
        IsConflict = result.Conflict;
        var current = await categoryAdmin.GetAsync(Seo.Id, cancellationToken);
        if (current is not null)
        {
            Apply(current);
            if (result.Conflict)
            {
                Seo.RowVersion = current.RowVersion;
                ModelState.Remove("Seo.RowVersion");
            }
        }

        return Page();
    }

    private void Apply(CategoryAdminItem category)
    {
        CategoryName = category.Name;
        var snippet = SeoFormulas.Resolve(
            new SeoFields(category.SeoTitle, category.SeoH1, category.SeoDescription),
            SeoFormulas.CategoryTitle(category.Name, category.SellerCount),
            SeoFormulas.CategoryDescription(category.Name, category.SellerCount),
            category.Name);
        SeoPreview = new SeoSnippetViewModel(snippet, site.Value.BrandName);
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        await LoadParentOptionsAsync(Input.Id, cancellationToken);

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await categoryAdmin.UpdateAsync(
            Input.Id, Input.Name, Input.Slug, Input.DisplayOrder, Input.ParentId, Input.RowVersion, userId,
            actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            IsConflict = result.Conflict;
            CategoryName = Input.Name;

            if (result.Conflict)
            {
                // Показываем текущую (серверную) версию строки для сверки — не молча подменяем
                // введённое пользователем, оно остаётся в форме. ModelState.Remove обязателен:
                // asp-for рендерит значение из ModelState (то, что реально пришло в POST), а не
                // из текущего Input.RowVersion — без сброса скрытое поле снова показало бы
                // отправленный (уже устаревший) токен, и повторное сохранение конфликтовало бы
                // бесконечно.
                var current = await categoryAdmin.GetAsync(Input.Id, cancellationToken);
                if (current is not null)
                {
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

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    /// <summary>
    /// Список родителей на выбор — вся категория-цель и её поддерево исключены: цикл через прямого
    /// предка ловит и сервер, но список не должен *предлагать* заведомо отклонённый вариант.
    /// </summary>
    private async Task LoadParentOptionsAsync(int excludeId, CancellationToken cancellationToken)
    {
        var all = await categoryAdmin.ListAsync(cancellationToken);
        var excluded = CategoryTreeBuilder.DescendantsOf(excludeId, all);
        excluded.Add(excludeId);
        ParentOptions = CategoryTreeBuilder.Build(all).Where(n => !excluded.Contains(n.Category.Id)).ToList();
    }

    public sealed class InputModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public int DisplayOrder { get; set; }

        public int? ParentId { get; set; }

        public uint RowVersion { get; set; }
    }

    public sealed class SeoInputModel
    {
        public int Id { get; set; }

        public string? Title { get; set; }

        public string? H1 { get; set; }

        public string? Description { get; set; }

        public uint RowVersion { get; set; }
    }
}
