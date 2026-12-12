namespace Ailot.Domain.Tests;

public class KpiAutoAcceptanceTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static Pilot Running()
    {
        var pilot = new Pilot("Пилот", "Точность маршрутизации 92 %", "executor-1", NowUtc);
        pilot.Start(NowUtc);
        return pilot;
    }

    [Fact]
    public void ImportKpiFact_Running_StoresFactAndSource()
    {
        var pilot = Running();

        pilot.ImportKpiFact(94.5m, KpiFactSource.Csv, NowUtc.AddHours(1));

        Assert.Equal(94.5m, pilot.KpiFactValue);
        Assert.Equal(KpiFactSource.Csv, pilot.KpiFactSource);
        Assert.Equal(NowUtc.AddHours(1), pilot.KpiFactImportedAtUtc);
    }

    [Fact]
    public void ImportKpiFact_Draft_Throws()
    {
        var pilot = new Pilot("Пилот", "KPI", "executor-1", NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.ImportKpiFact(1, KpiFactSource.Csv, NowUtc));
    }

    [Fact]
    public void ImportKpiFact_NegativeValue_Throws()
    {
        var pilot = Running();

        Assert.Throws<ArgumentOutOfRangeException>(() => pilot.ImportKpiFact(-1, KpiFactSource.Csv, NowUtc));
    }

    [Fact]
    public void ImportKpiFact_UnknownSource_Throws()
    {
        var pilot = Running();

        Assert.Throws<ArgumentException>(() => pilot.ImportKpiFact(1, KpiFactSource.None, NowUtc));
    }

    [Fact]
    public void IsKpiReached_AtLeast_ComparesFactToThreshold()
    {
        var pilot = Running();
        pilot.SetKpiThreshold(92, KpiDirection.AtLeast, NowUtc);
        pilot.ImportKpiFact(94, KpiFactSource.Csv, NowUtc);

        Assert.True(pilot.IsKpiReached);

        pilot.ImportKpiFact(90, KpiFactSource.Csv, NowUtc);
        Assert.False(pilot.IsKpiReached);
    }

    [Fact]
    public void IsKpiReached_AtMost_ComparesFactToThreshold()
    {
        var pilot = Running();
        pilot.SetKpiThreshold(30, KpiDirection.AtMost, NowUtc);
        pilot.ImportKpiFact(22, KpiFactSource.Csv, NowUtc);

        Assert.True(pilot.IsKpiReached);

        pilot.ImportKpiFact(31, KpiFactSource.Csv, NowUtc);
        Assert.False(pilot.IsKpiReached);
    }

    [Fact]
    public void IsKpiReached_WithoutThreshold_False()
    {
        var pilot = Running();
        pilot.ImportKpiFact(94, KpiFactSource.Csv, NowUtc);

        Assert.False(pilot.IsKpiReached);
    }

    [Fact]
    public void AutoAcceptKpi_Reached_ConfirmsWithBothSignatures()
    {
        var pilot = Running();
        pilot.SetKpiThreshold(92, KpiDirection.AtLeast, NowUtc);
        pilot.ImportKpiFact(94, KpiFactSource.Csv, NowUtc);

        pilot.AutoAcceptKpi(NowUtc.AddHours(2));

        Assert.Equal(PilotStatus.Confirmed, pilot.Status);
        Assert.Equal(NowUtc.AddHours(2), pilot.CustomerConfirmedAtUtc);
        Assert.Equal(NowUtc.AddHours(2), pilot.ExecutorConfirmedAtUtc);
        Assert.Equal(NowUtc.AddHours(2), pilot.KpiAcceptedByDataAtUtc);
    }

    [Fact]
    public void AutoAcceptKpi_NotReached_Throws()
    {
        var pilot = Running();
        pilot.SetKpiThreshold(92, KpiDirection.AtLeast, NowUtc);
        pilot.ImportKpiFact(90, KpiFactSource.Csv, NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.AutoAcceptKpi(NowUtc));
    }

    [Fact]
    public void SetKpiThreshold_Negative_Throws()
    {
        var pilot = Running();

        Assert.Throws<ArgumentOutOfRangeException>(() => pilot.SetKpiThreshold(-1, KpiDirection.AtLeast, NowUtc));
    }
}
