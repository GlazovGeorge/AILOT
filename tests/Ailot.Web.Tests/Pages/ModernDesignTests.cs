using Ailot.Web.Design;
using Ailot.Web.Options;
using Ailot.Web.Pages;
using Microsoft.AspNetCore.Mvc;

namespace Ailot.Web.Tests.Pages;

public sealed class ModernDesignTests
{
    [Fact]
    public void ThemeDefaults_AreTheNewVisualPalette()
    {
        var values = DesignTheme.ReadValues(new DesignOptions());
        Assert.Equal("#f8f9fc", values["Design:Colors:PageBackground"]);
        Assert.Equal("#17233b", values["Design:Colors:Text"]);
        Assert.Equal("#415cd8", values["Design:Colors:PrimaryButtonBackground"]);
        Assert.Equal("Inter", values["Design:Typography:H1:FontFamily"]);
        foreach (var field in DesignTheme.ColorFields)
        {
            Assert.Equal(field.DefaultValue, values[field.Key]);
        }
    }

    [Fact]
    public void ThemeEditor_ContinuesToApplySavedCustomColors()
    {
        var options = new DesignOptions { Colors = new DesignColorOptions { Accent = "#654321", Text = "#123456" } };
        var css = DesignTheme.BuildCss(options);
        Assert.Contains("--design-accent: #654321;", css);
        Assert.Contains("--design-text: #123456;", css);
        Assert.Contains("--font-display: var(--design-h1-family);", css);
    }

    [Fact]
    public void EarlierHomepagePreviewAddress_LeadsToCanonicalHome()
    {
        var redirect = Assert.IsType<RedirectToPageResult>(new HomeNextModel().OnGet());
        Assert.Equal("/Index", redirect.PageName);
    }

    [Theory]
    [InlineData("_Layout.cshtml")]
    [InlineData("_CabinetLayout.cshtml")]
    [InlineData("_ConsoleLayout.cshtml")]
    public void SharedLayouts_LoadModernComponentsAfterEditableTokens(string file)
    {
        var page = ReadSource("Pages", "Shared", file);
        var tokens = page.IndexOf("_DesignTokens", StringComparison.Ordinal);
        var styles = page.IndexOf("/css/modern.css", StringComparison.Ordinal);
        Assert.True(tokens >= 0 && styles > tokens);
    }

    [Fact]
    public void CanonicalHome_PreservesTheAntiforgeryProtectedAnalysisAndCatalog()
    {
        var page = ReadSource("Pages", "Index.cshtml");
        var script = ReadSource("wwwroot", "js", "home-next.js");
        Assert.Contains("@Html.AntiForgeryToken()", page);
        Assert.Contains("Model.Categories", page);
        Assert.Contains("Model.ImplementedSolutions", page);
        Assert.Contains("/?handler=Analyze", script);
        Assert.Contains("RequestVerificationToken", script);
    }

    private static string ReadSource(params string[] path)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(new[] { directory.FullName, "src", "Ailot.Web" }.Concat(path).ToArray());
            if (File.Exists(candidate)) return File.ReadAllText(candidate);
        }

        throw new FileNotFoundException(string.Join('/', path));
    }
}
