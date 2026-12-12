namespace Ailot.Domain.Tests;

public class PilotSyntheticDatasetTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static Pilot Draft() => new("Пилот", "KPI", "executor-1", NowUtc);

    [Fact]
    public void ChooseSyntheticDataset_Draft_StoresCode()
    {
        var pilot = Draft();

        pilot.ChooseSyntheticDataset("support-tickets", NowUtc.AddMinutes(1));

        Assert.Equal("support-tickets", pilot.SyntheticDatasetCode);
        Assert.Equal(NowUtc.AddMinutes(1), pilot.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ChooseSyntheticDataset_EmptyCode_Throws(string code)
    {
        var pilot = Draft();

        Assert.Throws<ArgumentException>(() => pilot.ChooseSyntheticDataset(code, NowUtc));
    }

    [Fact]
    public void ChooseSyntheticDataset_TooLongCode_Throws()
    {
        var pilot = Draft();

        Assert.Throws<ArgumentException>(() =>
            pilot.ChooseSyntheticDataset(new string('d', Pilot.SyntheticDatasetCodeMaxLength + 1), NowUtc));
    }

    [Fact]
    public void ChooseSyntheticDataset_RunningPilot_Throws()
    {
        var pilot = Draft();
        pilot.Start(NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.ChooseSyntheticDataset("crm-leads", NowUtc));
    }
}
