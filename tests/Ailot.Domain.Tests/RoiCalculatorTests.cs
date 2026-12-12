namespace Ailot.Domain.Tests;

public class RoiCalculatorTests
{
    [Fact]
    public void Estimate_PaidAmount_ComputesEffect()
    {
        var estimate = Ailot.Infrastructure.Catalog.RoiCalculator.Estimate(420_000_00, 20);

        Assert.Equal(420_000_00, estimate.PaidKopecks);
        Assert.Equal(84_000_00, estimate.ExpectedEffectKopecks);
        Assert.Equal(-336_000_00, estimate.NetKopecks);
    }

    [Fact]
    public void Estimate_Zero_ReturnsZero()
    {
        var estimate = Ailot.Infrastructure.Catalog.RoiCalculator.Estimate(0, 20);

        Assert.Equal(0, estimate.ExpectedEffectKopecks);
        Assert.Equal(0, estimate.NetKopecks);
    }

    [Fact]
    public void Estimate_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ailot.Infrastructure.Catalog.RoiCalculator.Estimate(-1, 20));
    }

    [Fact]
    public void Estimate_BadPercent_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ailot.Infrastructure.Catalog.RoiCalculator.Estimate(100, 101));
    }

    [Fact]
    public void MonthKey_FormatsMonth()
    {
        Assert.Equal("2026-12", Ailot.Infrastructure.Catalog.RoiCalculator.MonthKey(new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc)));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 2, 50)]
    [InlineData(2, 3, 67)]
    public void Share_ComputesPercent(int part, int total, int expected)
    {
        Assert.Equal(expected, Ailot.Infrastructure.Catalog.RoiCalculator.Share(part, total));
    }
}
