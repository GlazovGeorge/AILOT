using Market.Infrastructure.Catalog;

namespace Market.Infrastructure.Tests.Catalog;

public class HtmlSanitizerTests
{
    [Fact]
    public void Sanitize_ScriptTag_RemovedEntirely()
    {
        var result = HtmlSanitizer.Sanitize("<p>Текст</p><script>alert('x')</script>");

        Assert.DoesNotContain("script", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alert", result);
        Assert.Contains("<p>Текст</p>", result);
    }

    [Fact]
    public void Sanitize_DisallowedTag_UnwrapsKeepingText()
    {
        var result = HtmlSanitizer.Sanitize("<div onclick=\"evil()\">Текст</div>");

        Assert.DoesNotContain("<div", result);
        Assert.DoesNotContain("onclick", result);
        Assert.Contains("Текст", result);
    }

    [Fact]
    public void Sanitize_DisallowedAttribute_StrippedFromAllowedTag()
    {
        var result = HtmlSanitizer.Sanitize("<p onclick=\"evil()\" style=\"color:red\">Текст</p>");

        Assert.DoesNotContain("onclick", result);
        Assert.DoesNotContain("style", result);
        Assert.Contains("<p>Текст</p>", result);
    }

    [Fact]
    public void Sanitize_AllowedTagAndAttribute_Kept()
    {
        var result = HtmlSanitizer.Sanitize("<table><tr><td colspan=\"2\">Ячейка</td></tr></table>");

        Assert.Contains("<table>", result);
        Assert.Contains("colspan=\"2\"", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Sanitize_EmptyInput_ReturnsEmptyString(string? input)
    {
        Assert.Equal(string.Empty, HtmlSanitizer.Sanitize(input));
    }

    [Fact]
    public void Sanitize_H2_Kept()
    {
        var result = HtmlSanitizer.Sanitize("<h2>Заголовок</h2>");

        Assert.Contains("<h2>Заголовок</h2>", result);
    }

    [Fact]
    public void Sanitize_LinkWithHttpsHref_Kept()
    {
        var result = HtmlSanitizer.Sanitize("<a href=\"https://example.test/page\">Ссылка</a>");

        Assert.Contains("href=\"https://example.test/page\"", result);
        Assert.Contains("Ссылка", result);
    }

    [Fact]
    public void Sanitize_LinkWithHttpHref_Kept()
    {
        var result = HtmlSanitizer.Sanitize("<a href=\"http://example.test\">Ссылка</a>");

        Assert.Contains("href=\"http://example.test\"", result);
    }

    [Fact]
    public void Sanitize_LinkWithJavascriptHref_HrefStripped()
    {
        var result = HtmlSanitizer.Sanitize("<a href=\"javascript:alert(1)\">Ссылка</a>");

        Assert.DoesNotContain("javascript:", result);
        Assert.DoesNotContain("href", result);
        Assert.Contains("Ссылка", result);
    }

    [Fact]
    public void Sanitize_LinkWithNoHref_TagKeptWithoutHref()
    {
        var result = HtmlSanitizer.Sanitize("<a>Ссылка без адреса</a>");

        Assert.Contains("<a>Ссылка без адреса</a>", result);
    }

    [Fact]
    public void Sanitize_ImgTag_UnwrapsRemovingImage()
    {
        var result = HtmlSanitizer.Sanitize("<p>Текст</p><img src=\"x.jpg\" onerror=\"evil()\" />");

        Assert.DoesNotContain("<img", result);
        Assert.DoesNotContain("onerror", result);
        Assert.Contains("<p>Текст</p>", result);
    }

    [Fact]
    public void Sanitize_DetailsAndSummary_KeptWithoutAttributes()
    {
        var result = HtmlSanitizer.Sanitize("<details onclick=\"x()\"><summary>Вопрос</summary><p>Ответ</p></details>");

        Assert.Contains("<details>", result);
        Assert.Contains("<summary>Вопрос</summary>", result);
        Assert.DoesNotContain("onclick", result);
    }

    [Theory]
    [InlineData("/account/register", true)]
    [InlineData("https://example.org/x", true)]
    [InlineData("//evil.example/x", false)]
    [InlineData("javascript:alert(1)", false)]
    public void Sanitize_Href_KeepsSiteRelativeAndHttp_DropsOthers(string href, bool kept)
    {
        var result = HtmlSanitizer.Sanitize($"<a href=\"{href}\">ссылка</a>");

        Assert.Equal(kept, result.Contains("href=", StringComparison.OrdinalIgnoreCase));
    }
}
