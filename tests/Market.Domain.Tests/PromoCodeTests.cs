namespace Market.Domain.Tests;

public class PromoCodeTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    private static PromoCode Create(
        string code = "SUMMER-10", DiscountType type = DiscountType.Percent, long value = 10, int maxUses = 0,
        DateTime? fromUtc = null, DateTime? toUtc = null) =>
        new(1, code, fromUtc ?? NowUtc.AddDays(-1), toUtc ?? NowUtc.AddDays(1), type, value, maxUses, "заметка");

    [Fact]
    public void Constructor_NormalizesCode()
    {
        Assert.Equal("SUMMER-10", Create("  summer-10 ").Code);
        Assert.Equal("summer-10", PromoCode.Normalize("SUMMER-10").ToLowerInvariant());
    }

    [Theory]
    [InlineData("")]
    [InlineData("два слова")]
    [InlineData("code!")]
    public void Constructor_BadCode_Throws(string code)
    {
        Assert.Throws<ArgumentException>(() => Create(code));
    }

    [Fact]
    public void IsApplicableAt_ActiveWithinPeriodBelowLimit_True()
    {
        Assert.True(Create(maxUses: 3).IsApplicableAt(NowUtc));
    }

    [Fact]
    public void IsApplicableAt_Deactivated_False()
    {
        var code = Create();
        code.Deactivate();

        Assert.False(code.IsApplicableAt(NowUtc));
    }

    [Fact]
    public void IsApplicableAt_OutsidePeriod_False()
    {
        Assert.False(Create(fromUtc: NowUtc.AddDays(1), toUtc: NowUtc.AddDays(2)).IsApplicableAt(NowUtc));
    }

    // Лимит нельзя опустить ниже уже использованного — иначе счётчик «переполнился» бы задним числом.
    [Fact]
    public void UpdateDetails_MaxUsesBelowUses_Throws()
    {
        var code = Create(maxUses: 0);
        typeof(PromoCode).GetProperty(nameof(PromoCode.Uses))!.SetValue(code, 5);

        Assert.Throws<ArgumentException>(() => code.UpdateDetails(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 10, 4, string.Empty));
        Assert.Equal(0, code.MaxUses);
    }

    [Fact]
    public void UpdateDetails_MaxUsesEqualToUses_Accepted()
    {
        var code = Create(maxUses: 0);
        typeof(PromoCode).GetProperty(nameof(PromoCode.Uses))!.SetValue(code, 5);

        code.UpdateDetails(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 10, 5, string.Empty);

        Assert.Equal(5, code.MaxUses);
        Assert.True(code.IsExhausted);
    }

    [Fact]
    public void CalculateDiscount_AmountAbovePrice_ClampedToPrice()
    {
        Assert.Equal(10000, Create(type: DiscountType.Amount, value: 50000).CalculateDiscount(10000));
    }
}
