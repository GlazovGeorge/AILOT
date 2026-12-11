using Market.Web.Routing;
using Microsoft.AspNetCore.Http;

namespace Market.Web.Tests.Routing;

public class CanonicalUrlTests
{
    [Theory]
    [InlineData("/Catalog", "/catalog")]
    [InlineData("/Category/Detektory", "/category/detektory")]
    [InlineData("/PRODUCT/yurka-1-2", "/product/yurka-1-2")]
    public void TryNormalize_UppercaseSegment_LowercasesIt(string input, string expected)
    {
        var found = CanonicalUrl.TryNormalize(new PathString(input), out var normalized);

        Assert.True(found);
        Assert.Equal(expected, normalized.Value);
    }

    [Fact]
    public void TryNormalize_TrailingSlash_RemovesIt()
    {
        var found = CanonicalUrl.TryNormalize(new PathString("/catalog/"), out var normalized);

        Assert.True(found);
        Assert.Equal("/catalog", normalized.Value);
    }

    [Fact]
    public void TryNormalize_Root_ReturnsFalse()
    {
        var found = CanonicalUrl.TryNormalize(new PathString("/"), out _);

        Assert.False(found);
    }

    [Fact]
    public void TryNormalize_EmptyPath_ReturnsFalse()
    {
        var found = CanonicalUrl.TryNormalize(PathString.Empty, out _);

        Assert.False(found);
    }

    [Theory]
    [InlineData("/cabinet")]
    [InlineData("/console")]
    [InlineData("/console/products")]
    [InlineData("/account")]
    public void TryNormalize_NonPublicFirstSegment_ReturnsFalse(string path)
    {
        var found = CanonicalUrl.TryNormalize(new PathString(path), out _);

        Assert.False(found);
    }

    [Fact]
    public void TryNormalize_AlreadyCanonical_ReturnsFalse()
    {
        var found = CanonicalUrl.TryNormalize(new PathString("/catalog"), out _);

        Assert.False(found);
    }
}
