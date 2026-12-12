namespace Ailot.Domain.Tests;

public class PilotReportTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static PilotReport Create(
        string title = "Пилот",
        string baseline = "медиана 4 ч",
        string kpi = "точность 92 %",
        string conclusion = "KPI подтверждён",
        Guid? pilotId = null,
        Guid? caseId = null) =>
        new(pilotId ?? Guid.NewGuid(), title, baseline, kpi, conclusion, NowUtc, NowUtc, caseId, NowUtc.AddHours(1));

    [Fact]
    public void Constructor_StoresReport()
    {
        var report = Create();

        Assert.NotEqual(Guid.Empty, report.Id);
        Assert.Equal("Пилот", report.Title);
        Assert.Equal("медиана 4 ч", report.Baseline);
        Assert.Equal("точность 92 %", report.Kpi);
        Assert.Equal("KPI подтверждён", report.Conclusion);
        Assert.Equal(NowUtc.AddHours(1), report.PublishedAtUtc);
    }

    [Fact]
    public void Constructor_EmptyPilot_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PilotReport(Guid.Empty, "Пилот", "b", "k", "c", NowUtc, NowUtc, null, NowUtc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => Create(title: title));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyKpi_Throws(string kpi)
    {
        Assert.Throws<ArgumentException>(() => Create(kpi: kpi));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyConclusion_Throws(string conclusion)
    {
        Assert.Throws<ArgumentException>(() => Create(conclusion: conclusion));
    }

    [Fact]
    public void Constructor_TooLongBaseline_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(baseline: new string('b', PilotReport.BaselineMaxLength + 1)));
    }

    [Fact]
    public void Constructor_KeepsCaseLink()
    {
        var caseId = Guid.NewGuid();

        Assert.Equal(caseId, Create(caseId: caseId).ConfirmedCaseId);
    }
}
