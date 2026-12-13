using Ailot.Web.Design;
using Ailot.Web.Options;
using Ailot.Web.Pages;
using Ailot.Application;
using Ailot.Web.Analyst;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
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
    public void CanonicalHome_StartsWithProductsAndUsesSharedAnalyst()
    {
        var page = ReadSource("Pages", "Index.cshtml");
        var model = ReadSource("Pages", "Index.cshtml.cs");
        var dialog = ReadSource("Pages", "Shared", "_AiAnalystDialog.cshtml");
        var script = ReadSource("wwwroot", "js", "home-next.js");
        Assert.Contains("Model.Categories", page);
        Assert.Contains("Model.ImplementedSolutions", page);
        Assert.Contains("_ProductGrid", page);
        Assert.Contains("data-analyst-first-visit", page);
        Assert.Contains("asp-antiforgery=\"false\"", dialog);
        Assert.DoesNotContain("AntiForgeryToken()", dialog);
        Assert.Contains("GetAndStoreTokens(HttpContext)", model);
        Assert.Contains("no-store", model);
        Assert.Contains("/?handler=AnalystToken", script);
        Assert.Contains("/?handler=Analyze", script);
        Assert.Contains("RequestVerificationToken", script);
        Assert.Contains("localStorage.setItem(visitKey", script);
        Assert.Contains("!hasSeenIntro()", script);
        Assert.Contains("dialog.showModal()", script);
    }

    [Theory]
    [InlineData("_Layout.cshtml")]
    [InlineData("_CabinetLayout.cshtml")]
    [InlineData("_ConsoleLayout.cshtml")]
    public void AllSharedLayouts_AllowManualAnalystLaunch(string file)
    {
        var page = ReadSource("Pages", "Shared", file);
        Assert.Contains("_AiAnalystLaunch", page);
        Assert.Contains("_AiAnalystDialog", page);
        Assert.Contains("/js/home-next.js", page);
    }

    [Theory]
    [InlineData("intro")]
    [InlineData("return")]
    [InlineData("task")]
    [InlineData("loading")]
    [InlineData("review")]
    [InlineData("clarify")]
    [InlineData("recommendations")]
    [InlineData("prebrief")]
    public void AnalystFunnel_HasSeparateSlidesAndBackNavigation(string slide)
    {
        var markup = ReadSource("Pages", "Shared", "_AiAnalystDialog.cshtml");
        var script = ReadSource("wwwroot", "js", "home-next.js");
        Assert.Contains($"data-analyst-slide=\"{slide}\"", markup);
        Assert.Contains("data-analyst-back", markup);
        Assert.Contains("slides.forEach(slide => { slide.hidden = slide !== active; })", script);
        Assert.Contains("stack.push(current)", script);
        Assert.Contains("showFrame(stack.pop())", script);
        Assert.Contains("activeRequest.abort()", script);
    }

    [Fact]
    public void AnalystOutcome_ShowsEveryProblemAndTheSaveOfferOnTheSameSlide()
    {
        var markup = ReadSource("Pages", "Shared", "_AiAnalystDialog.cshtml");
        var script = ReadSource("wwwroot", "js", "home-next.js");
        Assert.Contains("analyst-outcome-layout", markup);
        Assert.Contains("Бесплатный ИИ-помощник", markup);
        Assert.Contains("data-analyst-save=\"signup\"", markup);
        Assert.Contains("product.problemTitle === item.title", script);
        Assert.Contains("/?handler=SaveAnalyst", script);
        Assert.Contains("analystAccount.bonusAvailable && !analystAccount.authenticated", script);
        Assert.Contains("data-analyst-compact", markup);
    }

    [Fact]
    public void AnalystReturnOffer_UsesRetargetingAndAnonymousAccountWithCooldown()
    {
        var markup = ReadSource("Pages", "Shared", "_AiAnalystDialog.cshtml");
        var script = ReadSource("wwwroot", "js", "home-next.js");
        Assert.Contains("data-analyst-return-start", markup);
        Assert.Contains("hn-return-bonus", markup);
        Assert.Contains("parameters.get('retargeting')", script);
        Assert.Contains("parameters.get('utm_medium')", script);
        Assert.Contains("!analystAccount.authenticated && !dialog.open", script);
        Assert.Contains("24 * 60 * 60 * 1000", script);
        Assert.Contains("markReturnSeen()", script);
    }

    [Fact]
    public void AnalystPrebriefBuildsFromCurrentAnalysisAndDownloadsLocally()
    {
        var markup = ReadSource("Pages", "Shared", "_AiAnalystDialog.cshtml");
        var script = ReadSource("wwwroot", "js", "home-next.js");
        Assert.Contains("data-analyst-prebrief", markup);
        Assert.Contains("data-analyst-download-prebrief", markup);
        Assert.Contains("prebriefFields(current)", script);
        Assert.Contains("URL.createObjectURL", script);
        Assert.Contains("не передаются в демо", markup);
        Assert.Contains("hn-top-picks", markup);
        Assert.Contains("shortList(products)", script);
    }

    [Fact]
    public void RegistrationBonus_EndsAfterDecember14InMoscow()
    {
        Assert.True(RegistrationBonus.IsAvailableAt(new DateTimeOffset(2026, 12, 14, 23, 59, 59, TimeSpan.FromHours(3))));
        Assert.False(RegistrationBonus.IsAvailableAt(new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.FromHours(3))));
    }

    [Fact]
    public async Task AnalystReportStore_RejectsInvalidSaveTokenBeforeAccessingDatabase()
    {
        var store = new AnalystReportStore(null!, new EphemeralDataProtectionProvider());
        Assert.False(await store.SaveAsync(new DefaultHttpContext(), "not-a-real-report", CancellationToken.None));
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
