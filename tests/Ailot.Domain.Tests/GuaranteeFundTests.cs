namespace Ailot.Domain.Tests;

public class GuaranteeFundTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_InitialBalance_WithTopUpOperation()
    {
        var fund = new GuaranteeFund(30_000_000, NowUtc);

        Assert.Equal(30_000_000, fund.BalanceKopecks);
        Assert.Single(fund.Operations);
        Assert.Equal(GuaranteeFundOperationKind.TopUp, fund.Operations[0].Kind);
    }

    [Fact]
    public void Constructor_NegativeBalance_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GuaranteeFund(-1, NowUtc));
    }

    [Fact]
    public void TopUp_IncreasesBalance()
    {
        var fund = new GuaranteeFund(10_000_000, NowUtc);

        fund.TopUp(5_000_000, "Пополнение", NowUtc.AddHours(1));

        Assert.Equal(15_000_000, fund.BalanceKopecks);
        Assert.Equal(2, fund.Operations.Count);
    }

    [Fact]
    public void Contribute_IncreasesBalanceAndKeepsPilot()
    {
        var fund = new GuaranteeFund(10_000_000, NowUtc);
        var pilotId = Guid.NewGuid();

        var operation = fund.Contribute(240_000, "Отчисление 2 %", pilotId, NowUtc);

        Assert.Equal(10_240_000, fund.BalanceKopecks);
        Assert.Equal(pilotId, operation.PilotId);
        Assert.True(operation.IsIncome);
    }

    [Fact]
    public void CanCover_RespectsLimitAndBalance()
    {
        var fund = new GuaranteeFund(10_000_000, NowUtc);

        Assert.True(fund.CanCover(5_000_000, 20_000_000));
        Assert.False(fund.CanCover(25_000_000, 20_000_000));
        Assert.False(fund.CanCover(15_000_000, 20_000_000));
        Assert.False(fund.CanCover(0, 20_000_000));
    }

    [Fact]
    public void PayOut_DecreasesBalance()
    {
        var fund = new GuaranteeFund(30_000_000, NowUtc);
        var pilotId = Guid.NewGuid();

        var operation = fund.PayOut(12_000_000, 20_000_000, "Возврат при провале", pilotId, NowUtc.AddDays(1));

        Assert.Equal(18_000_000, fund.BalanceKopecks);
        Assert.Equal(GuaranteeFundOperationKind.Payout, operation.Kind);
        Assert.False(operation.IsIncome);
    }

    [Fact]
    public void PayOut_OverLimit_Throws()
    {
        var fund = new GuaranteeFund(30_000_000, NowUtc);

        Assert.Throws<InvalidOperationException>(() => fund.PayOut(25_000_000, 20_000_000, "Возврат", null, NowUtc));
    }

    [Fact]
    public void PayOut_OverBalance_Throws()
    {
        var fund = new GuaranteeFund(5_000_000, NowUtc);

        Assert.Throws<InvalidOperationException>(() => fund.PayOut(6_000_000, 20_000_000, "Возврат", null, NowUtc));
    }

    [Fact]
    public void TopUp_NonPositive_Throws()
    {
        var fund = new GuaranteeFund(0, NowUtc);

        Assert.Throws<ArgumentOutOfRangeException>(() => fund.TopUp(0, "Пополнение", NowUtc));
    }
}
