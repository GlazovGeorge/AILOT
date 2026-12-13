using Ailot.Web.Demo;

namespace Ailot.Web.Tests.Pages;

public sealed class DemoScreenTests
{
    [Fact]
    public void AllScreensHaveUniqueRoutesAndAValidGroup()
    {
        Assert.Equal(65, DemoCatalog.Screens.Count);
        Assert.Equal(DemoCatalog.Screens.Count, DemoCatalog.Screens.Select(screen => screen.Slug).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var screen in DemoCatalog.Screens)
        {
            Assert.NotNull(DemoCatalog.FindGroup(screen.Group));
            Assert.Equal(screen, DemoCatalog.Find(screen.Slug));
            Assert.False(string.IsNullOrWhiteSpace(screen.Title));
            Assert.False(string.IsNullOrWhiteSpace(screen.Lead));
            Assert.True(screen.Cards.Length > 0 || screen.Metrics.Length > 0 || screen.Table is not null || screen.Form is not null || screen.Timeline.Length > 0 || screen.Messages.Length > 0);
        }
    }

    [Fact]
    public void LinksStayInsideDemoOrKnownPublicAndCabinetPages()
    {
        var permitted = new[] { "/", "/catalog", "/sellers", "/?analyst=open", "/?utm_medium=retargeting", "/cabinet/customer", "/cabinet/customer/documents", "/cabinet/products" };
        foreach (var screen in DemoCatalog.Screens)
        {
            var targets = screen.Actions.Select(link => link.Target)
                .Concat(screen.Cards.Select(card => card.Action?.Target))
                .Concat(screen.Table?.Rows.Select(row => row.Target) ?? []).OfType<string>();
            foreach (var target in targets)
            {
                Assert.True(DemoCatalog.Find(target) is not null || permitted.Contains(target), $"Invalid target {screen.Slug}: {target}");
            }
        }
    }

    [Fact]
    public void TablesAndChartsHaveConsistentDataShapes()
    {
        foreach (var screen in DemoCatalog.Screens)
        {
            if (screen.Table is not null)
            {
                foreach (var row in screen.Table.Rows) Assert.Equal(screen.Table.Columns.Length, row.Cells.Length);
            }
            foreach (var bar in screen.Chart) Assert.InRange(bar.Percent, 0, 100);
        }
    }

    [Fact]
    public void PresentationFunnelUsesRegistrationAndSeparateEngagementMetric()
    {
        var funnel = DemoCatalog.Find("funnel")!;
        Assert.Equal(new[] { 100, 40, 24, 18, 6 }, funnel.Chart.Select(bar => bar.Percent).ToArray());
        Assert.Contains(funnel.Metrics, metric => metric.Label == "Регистрации" && metric.Value == "60");
        Assert.Contains(funnel.Table!.Rows, row => row.Cells[0] == "clarify");
        Assert.Contains(funnel.Cards, card => card.Title == "Коэффициент вовлечения");
        Assert.Contains("не из реального трекинга", funnel.Note);
    }

    [Fact]
    public void PilotSeparatesBusinessKpisAndExecutorKpis()
    {
        var kpi = DemoCatalog.Find("kpi")!;
        Assert.Equal(2, kpi.Table!.Rows.Count(row => row.Cells[0].StartsWith("Бизнес:")));
        Assert.Equal(4, kpi.Table.Rows.Count(row => row.Cells[0].StartsWith("Исполнитель:")));
        var pilot = DemoCatalog.Find("pilot")!;
        Assert.Contains(pilot.Form!.Fields, field => field.Value == "≤ 4 рабочих часов");
        Assert.Contains(pilot.Timeline, step => step.Title == "Запуск решения");
    }

    [Fact]
    public void PresentationRoutesConnectTheWorkflowAndKeepDemoDataIsolated()
    {
        Assert.Contains(DemoCatalog.Find("task-draft")!.Actions, action => action.Target == "messages");
        Assert.Contains(DemoCatalog.Find("solution-presentation")!.Actions, action => action.Target == "messages");
        Assert.Contains(DemoCatalog.Find("escrow")!.Actions, action => action.Target == "case-confirmation");
        Assert.Contains(DemoCatalog.Find("case-confirmation")!.Actions, action => action.Target == "buyer-wallet");
        Assert.Contains("Реальный платёжный шлюз не вызывается", DemoCatalog.Find("escrow")!.Note);
        Assert.Contains("не утверждённый тариф", DemoCatalog.Find("escrow-register")!.Note);
    }

    [Fact]
    public void PresentationSimulationUsesOnlySessionStateAndExpectedControls()
    {
        string Read(params string[] path)
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                var candidate = Path.Combine(new[] { directory.FullName, "src", "Ailot.Web" }.Concat(path).ToArray());
                if (File.Exists(candidate)) return File.ReadAllText(candidate);
            }
            throw new FileNotFoundException(string.Join('/', path));
        }
        var script = Read("wwwroot", "js", "pitch-demo.js");
        var panels = Read("Pages", "Demo", "_PitchPanels.cshtml");
        Assert.Contains("sessionStorage.setItem(key", script);
        Assert.DoesNotContain("fetch(", script);
        Assert.DoesNotContain("localStorage", script);
        Assert.Contains("caseStage() !== 'confirmed'", script);
        Assert.Contains("payState() === 'accepted'", script);
        Assert.Contains("data-pitch-case-seller", panels);
        Assert.Contains("data-pitch-case-buyer", panels);
        Assert.Contains("data-pitch-case-verify", panels);
        Assert.Contains("data-pitch-economics-form", panels);
        Assert.Contains("data-pitch-escrow-action=\"pay\" disabled", panels);
    }
}
