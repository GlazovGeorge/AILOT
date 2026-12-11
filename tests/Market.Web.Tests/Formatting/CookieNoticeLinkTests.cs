using Market.Web.Formatting;
using Xunit;

namespace Market.Web.Tests.Formatting;

public class CookieNoticeLinkTests
{
    [Theory]
    [InlineData("/page/politika")]
    [InlineData("/")]
    [InlineData("https://example.test/privacy")]
    [InlineData("http://example.test/privacy")]
    public void SafeHref_keeps_a_site_path_and_a_plain_web_address(string address) =>
        Assert.Equal(address, CookieNoticeLink.SafeHref(address));

    [Fact]
    public void SafeHref_trims_the_address() =>
        Assert.Equal("/page/politika", CookieNoticeLink.SafeHref("  /page/politika  "));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("javascript:alert(1)")]
    [InlineData("JAVASCRIPT:alert(1)")]
    [InlineData("data:text/html;base64,AAAA")]
    [InlineData("//evil.example/page")]
    [InlineData("/\\evil.example")]
    [InlineData("politika")]
    [InlineData("example.test/privacy")]
    [InlineData("/page/with space")]
    [InlineData("ftp://example.test/file")]
    public void SafeHref_drops_everything_else(string? address) =>
        Assert.Null(CookieNoticeLink.SafeHref(address));
}
