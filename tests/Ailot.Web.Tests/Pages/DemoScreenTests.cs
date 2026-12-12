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
        var permitted = new[] { "/", "/catalog", "/sellers", "/?analyst=open", "/cabinet/customer", "/cabinet/customer/documents", "/cabinet/products" };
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
}
