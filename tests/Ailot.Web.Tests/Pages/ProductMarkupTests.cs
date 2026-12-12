using System.Text.RegularExpressions;

namespace Ailot.Web.Tests.Pages;

/// <summary>
/// Проверки разметки карточки товара, которые нельзя поймать сборкой: скрипт отзывов прячет
/// форму целиком, поэтому всё, что должно остаться видимым после отправки, лежит вне неё.
/// </summary>
public class ProductMarkupTests
{
    [Fact]
    public void ReviewSuccessMessage_IsOutsideReviewForm()
    {
        var markup = File.ReadAllText(FindProductPage());

        var form = Regex.Match(markup, @"<form\b[^>]*\bid=""review-form""[^>]*>.*?</form>", RegexOptions.Singleline);
        Assert.True(form.Success, "В карточке нет формы отзыва #review-form.");
        Assert.Contains("id=\"review-form-success\"", markup);
        Assert.DoesNotContain("id=\"review-form-success\"", form.Value);
    }

    [Fact]
    public void ReviewLoginLink_UsesRouteValueInsteadOfPercentEscapedRazorExpression()
    {
        var markup = File.ReadAllText(FindProductPage());
        Assert.Contains("asp-page=\"/Account/Login\" asp-route-returnUrl=\"", markup);
        Assert.Contains("/product/{Model.Product.Slug.Value}#reviews", markup);
        Assert.DoesNotContain("%2F@Model.Product.Slug.Value%23", markup);
    }

    private static string FindProductPage()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Ailot.Web", "Pages", "Product.cshtml");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Pages/Product.cshtml не найден выше каталога тестов.");
    }
}
