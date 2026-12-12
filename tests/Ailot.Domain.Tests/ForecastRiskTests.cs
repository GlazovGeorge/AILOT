namespace Ailot.Domain.Tests;

public class PilotForecastTests
{
    private static Ailot.Infrastructure.Catalog.PilotForecast.Input Input(
        bool baseline = false,
        bool kpi = false,
        int stages = 0,
        int confirmed = 0,
        int failed = 0,
        bool verified = false) =>
        new(baseline, kpi, stages, 5, confirmed, failed, verified);

    [Fact]
    public void EmptyPilot_BaseForecast()
    {
        var forecast = Ailot.Infrastructure.Catalog.PilotForecast.Estimate(Input());

        Assert.Equal(50, forecast.Probability);
        Assert.Equal("средняя", forecast.Level);
        Assert.NotEmpty(forecast.Factors);
        Assert.Contains("не гарантия", forecast.Disclaimer);
    }

    [Fact]
    public void ReadyPilot_HigherProbability()
    {
        var forecast = Ailot.Infrastructure.Catalog.PilotForecast.Estimate(
            Input(baseline: true, kpi: true, stages: 4, confirmed: 2, verified: true));

        Assert.True(forecast.Probability >= 85);
        Assert.Equal("высокая", forecast.Level);
    }

    [Fact]
    public void FailedHistory_LowersProbability()
    {
        var forecast = Ailot.Infrastructure.Catalog.PilotForecast.Estimate(Input(failed: 2));

        Assert.True(forecast.Probability < 50);
        Assert.True(forecast.Probability >= 5);
    }

    [Fact]
    public void Probability_ClampedBelowHundred()
    {
        var forecast = Ailot.Infrastructure.Catalog.PilotForecast.Estimate(
            Input(baseline: true, kpi: true, stages: 5, confirmed: 10, verified: true));

        Assert.Equal(95, forecast.Probability);
    }
}

public class SellerRiskTests
{
    private static Ailot.Infrastructure.Catalog.SellerRisk.Input Input(
        int confirmed = 0,
        int failed = 0,
        int disputes = 0,
        int fraud = 0,
        bool verified = true) =>
        new(confirmed, failed, disputes, fraud, verified);

    [Fact]
    public void CleanSeller_LowRisk()
    {
        var risk = Ailot.Infrastructure.Catalog.SellerRisk.Estimate(Input(confirmed: 3));

        Assert.Equal(0, risk.Score);
        Assert.Equal("низкий", risk.Level);
        Assert.Contains(risk.Reasons, reason => reason.Contains("проверен", StringComparison.Ordinal));
    }

    [Fact]
    public void FailedPilots_RaiseRisk()
    {
        var risk = Ailot.Infrastructure.Catalog.SellerRisk.Estimate(Input(failed: 2));

        Assert.True(risk.Score >= 25);
        Assert.Contains(risk.Reasons, reason => reason.Contains("провалено", StringComparison.Ordinal));
    }

    [Fact]
    public void FraudSignals_HighRisk()
    {
        var risk = Ailot.Infrastructure.Catalog.SellerRisk.Estimate(Input(fraud: 3));

        Assert.True(risk.Score >= 60);
        Assert.Equal("высокий", risk.Level);
        Assert.Contains(risk.Reasons, reason => reason.Contains("антифрод", StringComparison.Ordinal));
    }

    [Fact]
    public void UnverifiedSeller_HigherRisk()
    {
        var verified = Ailot.Infrastructure.Catalog.SellerRisk.Estimate(Input(verified: true));
        var unverified = Ailot.Infrastructure.Catalog.SellerRisk.Estimate(Input(verified: false));

        Assert.True(unverified.Score > verified.Score);
        Assert.Contains(unverified.Reasons, reason => reason.Contains("не прошёл проверку", StringComparison.Ordinal));
    }

    [Fact]
    public void Score_ClampedToHundred()
    {
        var risk = Ailot.Infrastructure.Catalog.SellerRisk.Estimate(Input(failed: 5, disputes: 5, fraud: 5));

        Assert.Equal(100, risk.Score);
    }
}
