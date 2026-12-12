namespace Ailot.Domain.Tests;

public class PilotWarrantyTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static Pilot Confirmed()
    {
        var pilot = new Pilot("Пилот", "KPI", "executor-1", NowUtc);
        pilot.Start(NowUtc);
        pilot.Confirm(NowUtc);
        return pilot;
    }

    [Fact]
    public void StartWarranty_OnConfirmed_SetsWindow()
    {
        var pilot = Confirmed();

        pilot.StartWarranty(30, NowUtc.AddDays(1));

        Assert.Equal(30, pilot.WarrantyDays);
        Assert.Equal(NowUtc.AddDays(31), pilot.WarrantyEndsAtUtc);
        Assert.True(pilot.IsWarrantyActive(NowUtc.AddDays(10)));
        Assert.False(pilot.IsWarrantyActive(NowUtc.AddDays(32)));
    }

    [Fact]
    public void StartWarranty_OnRunning_Throws()
    {
        var pilot = new Pilot("Пилот", "KPI", "executor-1", NowUtc);
        pilot.Start(NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.StartWarranty(30, NowUtc));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(400)]
    public void StartWarranty_BadDays_Throws(int days)
    {
        var pilot = Confirmed();

        Assert.Throws<ArgumentOutOfRangeException>(() => pilot.StartWarranty(days, NowUtc));
    }

    [Fact]
    public void ClaimWarranty_WithinWindow_SetsMoment()
    {
        var pilot = Confirmed();
        pilot.StartWarranty(30, NowUtc);

        pilot.ClaimWarranty(NowUtc.AddDays(5));

        Assert.Equal(NowUtc.AddDays(5), pilot.WarrantyClaimedAtUtc);
    }

    [Fact]
    public void ClaimWarranty_AfterWindow_Throws()
    {
        var pilot = Confirmed();
        pilot.StartWarranty(30, NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.ClaimWarranty(NowUtc.AddDays(31)));
    }

    [Fact]
    public void ClaimWarranty_Twice_Throws()
    {
        var pilot = Confirmed();
        pilot.StartWarranty(30, NowUtc);
        pilot.ClaimWarranty(NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.ClaimWarranty(NowUtc));
    }

    [Fact]
    public void ClaimWarranty_WithoutWarranty_Throws()
    {
        var pilot = Confirmed();

        Assert.Throws<InvalidOperationException>(() => pilot.ClaimWarranty(NowUtc));
    }
}
