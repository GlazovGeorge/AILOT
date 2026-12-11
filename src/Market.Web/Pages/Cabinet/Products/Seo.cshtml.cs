using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.Options;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Cabinet.Products;

public class SeoModel(IProductAdminService productAdmin, IOptionsSnapshot<SiteOptions> site) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public SeoInputModel Input { get; set; } = new();

    public string ProductName { get; private set; } = string.Empty;

    public SeoSnippetViewModel? Preview { get; private set; }

    public bool IsConflict { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        Input = new SeoInputModel
        {
            Title = product.SeoTitle,
            H1 = product.SeoH1,
            Description = product.SeoDescription,
            RowVersion = product.RowVersion,
        };
        Apply(product);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await productAdmin.UpdateSeoAsync(
            CurrentUserId, Id, new SeoInput(Input.Title, Input.H1, Input.Description), Input.RowVersion, cancellationToken);

        if (result.Outcome == ProductOperationOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ProductOperationOutcome.Success)
        {
            return RedirectToPage("/Cabinet/Products/Seo", new { id = Id });
        }

        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is not null)
        {
            Apply(product);
        }

        if (result.Outcome == ProductOperationOutcome.Conflict)
        {
            IsConflict = true;
            if (product is not null)
            {
                // Тот же приём, что на карточке товара: показываем серверный токен для повторного
                // сохранения, введённое остаётся в форме.
                Input.RowVersion = product.RowVersion;
                ModelState.Remove("Input.RowVersion");
            }

            return Page();
        }

        ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
        return Page();
    }

    private void Apply(ProductEditItem product)
    {
        ProductName = product.Name;
        var seo = new SeoFields(product.SeoTitle, product.SeoH1, product.SeoDescription);
        var snippet = SeoFormulas.Resolve(
            seo,
            SeoFormulas.ProductTitle(product.Name, product.SellerName),
            SeoFormulas.ProductDescription(product.Name, product.ShortDescription, product.SellerName, product.PriceKopecks),
            product.Name);
        Preview = new SeoSnippetViewModel(snippet, site.Value.BrandName);
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class SeoInputModel
    {
        public string? Title { get; set; }

        public string? H1 { get; set; }

        public string? Description { get; set; }

        public uint RowVersion { get; set; }
    }
}
