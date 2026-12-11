namespace Market.Domain.Tests;

public class SlugTests
{
    [Theory]
    [InlineData("bearing-608")]
    [InlineData("a")]
    [InlineData("multi-part-slug-3")]
    [InlineData("Product")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("double--hyphen")]
    [InlineData("HRC_MAK2")]
    [InlineData("antenna--setka--1-1-1-7-AntenaSetka")]
    public void Create_ValidValue_ReturnsSlugWithSameValue(string value)
    {
        var slug = Slug.Create(value);

        Assert.Equal(value, slug.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("has space")]
    [InlineData("подшипник")]
    [InlineData("product/slug")]
    public void Create_InvalidValue_Throws(string value)
    {
        Assert.Throws<ArgumentException>(() => Slug.Create(value));
    }

    [Fact]
    public void Equals_SameValue_AreEqual()
    {
        var a = Slug.Create("bearing-608");
        var b = Slug.Create("bearing-608");

        Assert.Equal(a, b);
    }
}
