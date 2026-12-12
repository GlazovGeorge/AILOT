namespace Ailot.Domain.Tests;

public class ProSubscriptionTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static ProSubscription Create() => new("Glazov AI", 5, 10, NowUtc);

    [Fact]
    public void Constructor_FreePlan()
    {
        var subscription = Create();

        Assert.NotEqual(Guid.Empty, subscription.Id);
        Assert.Equal(ProPlan.Free, subscription.Plan);
        Assert.False(subscription.IsPro);
        Assert.Equal(0, subscription.MonthlyPriceKopecks);
        Assert.Equal(5, subscription.MaxSolutions);
        Assert.Equal(10, subscription.MaxResponses);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new ProSubscription(name, 5, 10, NowUtc));
    }

    [Fact]
    public void Upgrade_ToPro_SetsLimits()
    {
        var subscription = Create();

        subscription.Upgrade(490_000, 20, 50, NowUtc.AddDays(30), NowUtc);

        Assert.True(subscription.IsPro);
        Assert.Equal(490_000, subscription.MonthlyPriceKopecks);
        Assert.Equal(20, subscription.MaxSolutions);
        Assert.Equal(50, subscription.MaxResponses);
        Assert.Equal(NowUtc.AddDays(30), subscription.UntilUtc);
    }

    [Fact]
    public void Upgrade_PastPeriod_Throws()
    {
        var subscription = Create();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            subscription.Upgrade(490_000, 20, 50, NowUtc, NowUtc));
    }

    [Fact]
    public void RegisterResponse_WithinLimit_Increases()
    {
        var subscription = Create();

        subscription.RegisterResponse(NowUtc);

        Assert.Equal(1, subscription.ResponsesUsed);
    }

    [Fact]
    public void RegisterResponse_OverLimit_Throws()
    {
        var subscription = Create();
        for (var index = 0; index < 10; index++)
        {
            subscription.RegisterResponse(NowUtc);
        }

        Assert.Throws<InvalidOperationException>(() => subscription.RegisterResponse(NowUtc));
    }

    [Fact]
    public void Cancel_ReturnsFreeLimits()
    {
        var subscription = Create();
        subscription.Upgrade(490_000, 20, 50, NowUtc.AddDays(30), NowUtc);

        subscription.Cancel(5, 10, NowUtc.AddDays(5));

        Assert.False(subscription.IsPro);
        Assert.Equal(0, subscription.MonthlyPriceKopecks);
        Assert.Equal(5, subscription.MaxSolutions);
        Assert.Null(subscription.UntilUtc);
    }

    [Fact]
    public void StartNewPeriod_ResetsResponses()
    {
        var subscription = Create();
        subscription.RegisterResponse(NowUtc);

        subscription.StartNewPeriod(NowUtc.AddDays(30));

        Assert.Equal(0, subscription.ResponsesUsed);
    }
}
