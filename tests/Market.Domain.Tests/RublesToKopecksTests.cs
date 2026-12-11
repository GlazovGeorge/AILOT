namespace Market.Domain.Tests;

public class RublesToKopecksTests
{
    [Theory]
    [InlineData("12,5", 1250)]
    [InlineData("12.50", 1250)]
    [InlineData("12", 1200)]
    [InlineData("0", 0)]
    [InlineData(" 99,99 ", 9999)]
    public void TryParse_ValidInput_ReturnsKopecks(string input, long expectedKopecks)
    {
        var succeeded = RublesToKopecks.TryParse(input, out var kopecks, out var error);

        Assert.True(succeeded);
        Assert.Equal(expectedKopecks, kopecks);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void TryParse_Empty_Fails(string? input)
    {
        var succeeded = RublesToKopecks.TryParse(input, out _, out var error);

        Assert.False(succeeded);
        Assert.NotNull(error);
    }

    [Fact]
    public void TryParse_Negative_Fails()
    {
        var succeeded = RublesToKopecks.TryParse("-1", out _, out var error);

        Assert.False(succeeded);
        Assert.NotNull(error);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("12,50,00")]
    public void TryParse_NotANumber_Fails(string input)
    {
        var succeeded = RublesToKopecks.TryParse(input, out _, out var error);

        Assert.False(succeeded);
        Assert.NotNull(error);
    }
}
