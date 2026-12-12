namespace Ailot.Domain.Tests;

public class BenchmarkCalculatorTests
{
    [Fact]
    public void Median_OddCount_Middle()
    {
        Assert.Equal(20m, Ailot.Infrastructure.Catalog.BenchmarkCalculator.Median([10m, 30m, 20m]));
    }

    [Fact]
    public void Median_EvenCount_Average()
    {
        Assert.Equal(15m, Ailot.Infrastructure.Catalog.BenchmarkCalculator.Median([10m, 20m]));
    }

    [Fact]
    public void Median_Empty_Zero()
    {
        Assert.Equal(0m, Ailot.Infrastructure.Catalog.BenchmarkCalculator.Median([]));
    }

    [Fact]
    public void Build_BelowMinSample_Suppressed()
    {
        var metric = Ailot.Infrastructure.Catalog.BenchmarkCalculator.Build("Цена", "₽", [100m, 200m], minSample: 3);

        Assert.True(metric.Suppressed);
        Assert.Equal(2, metric.Sample);
    }

    [Fact]
    public void Build_EnoughSample_NotSuppressed()
    {
        var metric = Ailot.Infrastructure.Catalog.BenchmarkCalculator.Build("Цена", "₽", [100m, 200m, 300m], minSample: 3);

        Assert.False(metric.Suppressed);
        Assert.Equal(200m, metric.Value);
    }

    [Fact]
    public void Build_Empty_Suppressed()
    {
        var metric = Ailot.Infrastructure.Catalog.BenchmarkCalculator.Build("Цена", "₽", [], minSample: 3);

        Assert.True(metric.Suppressed);
        Assert.Equal(0, metric.Sample);
    }

    [Theory]
    [InlineData(180, 200, -10)]
    [InlineData(220, 200, 10)]
    [InlineData(200, 200, 0)]
    public void DeltaPercent_Computed(double platform, double market, int expected)
    {
        Assert.Equal(expected, Ailot.Infrastructure.Catalog.BenchmarkCalculator.DeltaPercent((decimal)platform, (decimal)market));
    }

    [Fact]
    public void DeltaPercent_ZeroMarket_Zero()
    {
        Assert.Equal(0, Ailot.Infrastructure.Catalog.BenchmarkCalculator.DeltaPercent(100, 0));
    }
}

public class MarketingTests
{
    [Fact]
    public void Visit_Constructor_NormalizesSource()
    {
        var visit = new AttributionVisit("Google", "CPC", "brand", "/catalog", DateTime.UtcNow);

        Assert.Equal("google", visit.Source);
        Assert.Equal("cpc", visit.Medium);
        Assert.Equal("brand", visit.Campaign);
    }

    [Fact]
    public void Visit_EmptySource_Throws()
    {
        Assert.Throws<ArgumentException>(() => new AttributionVisit(" ", "cpc", "brand", "/", DateTime.UtcNow));
    }

    [Fact]
    public void Deal_Constructor_StoresAmount()
    {
        var deal = new AttributionDeal(Guid.NewGuid(), 180_000_00, DateTime.UtcNow);

        Assert.Equal(180_000_00, deal.AmountKopecks);
    }

    [Fact]
    public void Deal_ZeroAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AttributionDeal(Guid.NewGuid(), 0, DateTime.UtcNow));
    }
}
