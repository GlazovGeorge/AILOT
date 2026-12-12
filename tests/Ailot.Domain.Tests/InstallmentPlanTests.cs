namespace Ailot.Domain.Tests;

public class InstallmentPlanTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static InstallmentPlan Create(
        long total = 120_000_00,
        int downPercent = 30,
        int months = 6,
        string partner = "Демо-Банк",
        Guid? pilotId = null) =>
        new(pilotId ?? Guid.NewGuid(), total, downPercent, months, partner, NowUtc);

    [Fact]
    public void Schedule_DownPaymentAndMonthlyParts_AddUpToTotal()
    {
        var plan = Create();

        Assert.Equal(7, plan.Payments.Count);
        Assert.Equal(36_000_00, plan.DownPaymentKopecks);
        Assert.Equal(36_000_00, plan.Payments[0].AmountKopecks);
        Assert.Equal(NowUtc.Date, plan.Payments[0].DueDate);
        Assert.Equal(120_000_00, plan.Payments.Sum(p => p.AmountKopecks));
        Assert.All(plan.Payments, p => Assert.Equal(InstallmentPaymentStatus.Pending, p.Status));
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, plan.Payments.Select(p => p.Sequence).ToArray());
    }

    [Fact]
    public void Schedule_DueDates_StepMonthly()
    {
        var plan = Create(months: 3, downPercent: 0);

        Assert.Equal(3, plan.Payments.Count);
        Assert.Equal(NowUtc.Date, plan.Payments[0].DueDate);
        Assert.Equal(NowUtc.Date.AddMonths(1), plan.Payments[1].DueDate);
        Assert.Equal(NowUtc.Date.AddMonths(2), plan.Payments[2].DueDate);
    }

    [Fact]
    public void Schedule_Remainder_GoesToLastPayment()
    {
        var plan = Create(total: 100_001, downPercent: 0, months: 3);

        Assert.Equal(100_001, plan.Payments.Sum(p => p.AmountKopecks));
        Assert.Equal(33_333, plan.Payments[0].AmountKopecks);
        Assert.Equal(33_335, plan.Payments[2].AmountKopecks);
    }

    [Fact]
    public void PayNext_PaysInOrder()
    {
        var plan = Create();

        plan.PayNext(NowUtc);
        plan.PayNext(NowUtc.AddDays(1));

        Assert.Equal(InstallmentPaymentStatus.Paid, plan.Payments[0].Status);
        Assert.Equal(InstallmentPaymentStatus.Paid, plan.Payments[1].Status);
        Assert.Equal(InstallmentPaymentStatus.Pending, plan.Payments[2].Status);
        Assert.Equal(50_000_00, plan.PaidKopecks);
        Assert.False(plan.IsCompleted);
    }

    [Fact]
    public void PayNext_AllPayments_PlanCompleted()
    {
        var plan = Create(months: 2, downPercent: 0);

        plan.PayNext(NowUtc);
        var last = plan.PayNext(NowUtc);

        Assert.True(plan.IsCompleted);
        Assert.Equal(120_000_00, plan.PaidKopecks);
        Assert.Equal(NowUtc, last.PaidAtUtc);
        Assert.Throws<InvalidOperationException>(() => plan.PayNext(NowUtc));
    }

    [Fact]
    public void MarkPaid_Twice_Throws()
    {
        var plan = Create();
        plan.Payments[0].MarkPaid(NowUtc);

        Assert.Throws<InvalidOperationException>(() => plan.Payments[0].MarkPaid(NowUtc));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveTotal_Throws(long total)
    {
        Assert.Throws<ArgumentException>(() => Create(total: total));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(91)]
    public void Constructor_BadDownPercent_Throws(int percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(downPercent: percent));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Constructor_BadMonths_Throws(int months)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(months: months));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyPartner_Throws(string partner)
    {
        Assert.Throws<ArgumentException>(() => Create(partner: partner));
    }
}
