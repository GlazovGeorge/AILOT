namespace Ailot.Domain.Tests;

public class PilotPlaybookTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static Pilot Draft() => new("Пилот", "KPI", "executor-1", NowUtc);

    [Fact]
    public void ApplyPlaybook_NewPilot_StoresCode()
    {
        var pilot = Draft();

        pilot.ApplyPlaybook("pilot-3-weeks", NowUtc.AddMinutes(1));

        Assert.Equal("pilot-3-weeks", pilot.PlaybookCode);
        Assert.Equal(NowUtc.AddMinutes(1), pilot.PlaybookAppliedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ApplyPlaybook_EmptyCode_Throws(string code)
    {
        var pilot = Draft();

        Assert.Throws<ArgumentException>(() => pilot.ApplyPlaybook(code, NowUtc));
    }

    [Fact]
    public void ApplyPlaybook_TooLongCode_Throws()
    {
        var pilot = Draft();

        Assert.Throws<ArgumentException>(() =>
            pilot.ApplyPlaybook(new string('p', Pilot.PlaybookCodeMaxLength + 1), NowUtc));
    }

    [Fact]
    public void ApplyPlaybook_RunningPilot_Throws()
    {
        var pilot = Draft();
        pilot.Start(NowUtc);

        Assert.Throws<InvalidOperationException>(() => pilot.ApplyPlaybook("pilot-3-weeks", NowUtc));
    }
}
