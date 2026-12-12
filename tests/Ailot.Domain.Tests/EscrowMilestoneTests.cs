namespace Ailot.Domain.Tests;

public class EscrowMilestoneTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static readonly (string Title, int Percent)[] Plan =
    [
        ("Старт", 30),
        ("Демо", 30),
        ("KPI", 40),
    ];

    private static Escrow Held(long amountKopecks = 120_000_00)
    {
        var escrow = new Escrow(null, "ООО «Ромашка»", amountKopecks, NowUtc);
        escrow.Hold(NowUtc);
        return escrow;
    }

    [Fact]
    public void PlanMilestones_SplitsAmountAndLastTakesRemainder()
    {
        var escrow = Held(100_001);

        escrow.PlanMilestones(Plan);

        Assert.True(escrow.HasMilestones);
        Assert.Equal(3, escrow.Milestones.Count);
        Assert.Equal(new long[] { 30_000, 30_000, 40_001 }, escrow.Milestones.Select(m => m.AmountKopecks));
        Assert.Equal(100_001, escrow.Milestones.Sum(m => m.AmountKopecks));
        Assert.All(escrow.Milestones, m => Assert.Equal(EscrowMilestoneStatus.Pending, m.Status));
    }

    [Fact]
    public void PlanMilestones_WithoutHeldMoney_Throws()
    {
        var escrow = new Escrow(null, "ООО «Ромашка»", 100_000, NowUtc);

        Assert.Throws<InvalidOperationException>(() => escrow.PlanMilestones(Plan));
    }

    [Fact]
    public void PlanMilestones_SharesNotOneHundred_Throws()
    {
        var escrow = Held();

        Assert.Throws<ArgumentException>(() => escrow.PlanMilestones([("Старт", 30), ("Демо", 20)]));
    }

    [Fact]
    public void PlanMilestones_Twice_Throws()
    {
        var escrow = Held();
        escrow.PlanMilestones(Plan);

        Assert.Throws<InvalidOperationException>(() => escrow.PlanMilestones(Plan));
    }

    [Fact]
    public void UnlockNextMilestone_UnlocksFirstPendingOnly()
    {
        var escrow = Held();
        escrow.PlanMilestones(Plan);

        var unlocked = escrow.UnlockNextMilestone(NowUtc);

        Assert.Equal("Старт", unlocked.Title);
        Assert.Equal(EscrowMilestoneStatus.Unlocked, escrow.Milestones[0].Status);
        Assert.Equal(NowUtc, escrow.Milestones[0].UnlockedAtUtc);
        Assert.Equal(EscrowMilestoneStatus.Pending, escrow.Milestones[1].Status);
    }

    [Fact]
    public void UnlockNextMilestone_PreviousNotPaid_Throws()
    {
        var escrow = Held();
        escrow.PlanMilestones(Plan);
        escrow.UnlockNextMilestone(NowUtc);

        Assert.Throws<InvalidOperationException>(() => escrow.UnlockNextMilestone(NowUtc));
    }

    [Fact]
    public void PayNextMilestone_NotUnlocked_Throws()
    {
        var escrow = Held();
        escrow.PlanMilestones(Plan);

        Assert.Throws<InvalidOperationException>(() => escrow.PayNextMilestone(0, NowUtc));
    }

    [Fact]
    public void PayMilestones_Separately_LastPaymentClosesEscrow()
    {
        var escrow = Held(100_000);
        escrow.PlanMilestones(Plan);

        for (var i = 0; i < 3; i++)
        {
            escrow.UnlockNextMilestone(NowUtc);
            escrow.PayNextMilestone(3_000, NowUtc);
        }

        Assert.All(escrow.Milestones, m => Assert.Equal(EscrowMilestoneStatus.Paid, m.Status));
        Assert.Equal(100_000, escrow.PaidMilestonesKopecks);
        Assert.Equal(EscrowStatus.Paid, escrow.Status);
        Assert.Equal(3_000, escrow.CommissionKopecks);
        Assert.Equal(NowUtc, escrow.MovedAtUtc);
    }

    [Fact]
    public void PayMilestones_PartiallyPaid_EscrowStaysHeld()
    {
        var escrow = Held(100_000);
        escrow.PlanMilestones(Plan);
        escrow.UnlockNextMilestone(NowUtc);
        escrow.PayNextMilestone(3_000, NowUtc);

        Assert.Equal(30_000, escrow.PaidMilestonesKopecks);
        Assert.Equal(EscrowStatus.Held, escrow.Status);
        Assert.Null(escrow.MovedAtUtc);
    }

    [Fact]
    public void LinkPilot_AttachesFreeEscrow()
    {
        var escrow = Held();
        var pilotId = Guid.NewGuid();

        escrow.LinkPilot(pilotId);

        Assert.Equal(pilotId, escrow.PilotId);
    }

    [Fact]
    public void LinkPilot_AlreadyAttached_Throws()
    {
        var escrow = Held();
        escrow.LinkPilot(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => escrow.LinkPilot(Guid.NewGuid()));
    }
}
