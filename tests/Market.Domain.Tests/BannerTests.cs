namespace Market.Domain.Tests;

public class BannerTests
{
    private static Banner CreateBanner(DateTime? showFromUtc = null, DateTime? showToUtc = null) =>
        new("Заголовок", "Подзаголовок", "b/img.webp", "Alt-текст", string.Empty, false, showFromUtc, showToUtc, 0);

    [Fact]
    public void Constructor_ValidData_CreatesVisibleBanner()
    {
        var banner = CreateBanner();

        Assert.True(banner.IsVisible);
        Assert.Equal("Заголовок", banner.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(
            () => new Banner(title, "Sub", "b/img.webp", "Alt", string.Empty, false, null, null, 0));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyAlt_Throws(string alt)
    {
        Assert.Throws<ArgumentException>(
            () => new Banner("Title", "Sub", "b/img.webp", alt, string.Empty, false, null, null, 0));
    }

    [Fact]
    public void Constructor_ShowFromAfterShowTo_Throws()
    {
        var from = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        Assert.Throws<ArgumentException>(
            () => new Banner("Title", "Sub", "b/img.webp", "Alt", string.Empty, false, from, to, 0));
    }

    [Fact]
    public void IsActiveNow_NoScheduleAndVisible_ReturnsTrue()
    {
        var banner = CreateBanner();

        Assert.True(banner.IsActiveNow(DateTime.UtcNow));
    }

    [Fact]
    public void IsActiveNow_Deactivated_ReturnsFalse()
    {
        var banner = CreateBanner();
        banner.Deactivate();

        Assert.False(banner.IsActiveNow(DateTime.UtcNow));
    }

    [Fact]
    public void IsActiveNow_ExpiredSchedule_ReturnsFalse()
    {
        var now = DateTime.UtcNow;
        var banner = CreateBanner(showFromUtc: now.AddDays(-10), showToUtc: now.AddDays(-1));

        Assert.False(banner.IsActiveNow(now));
    }

    [Fact]
    public void IsActiveNow_NotYetStarted_ReturnsFalse()
    {
        var now = DateTime.UtcNow;
        var banner = CreateBanner(showFromUtc: now.AddDays(1));

        Assert.False(banner.IsActiveNow(now));
    }

    [Fact]
    public void IsActiveNow_WithinSchedule_ReturnsTrue()
    {
        var now = DateTime.UtcNow;
        var banner = CreateBanner(showFromUtc: now.AddDays(-1), showToUtc: now.AddDays(1));

        Assert.True(banner.IsActiveNow(now));
    }

    [Fact]
    public void SetImage_EmptyPath_Throws()
    {
        var banner = CreateBanner();

        Assert.Throws<ArgumentException>(() => banner.SetImage(" "));
    }

    [Fact]
    public void UpdateDetails_ValidData_UpdatesFields()
    {
        var banner = CreateBanner();

        banner.UpdateDetails("Новый заголовок", "Новый подзаголовок", "Новый alt", "/category/tools", false, null, null);

        Assert.Equal("Новый заголовок", banner.Title);
        Assert.Equal("/category/tools", banner.LinkUrl);
    }

    [Fact]
    public void Activate_Deactivate_ToggleIsVisible()
    {
        var banner = CreateBanner();

        banner.Deactivate();
        Assert.False(banner.IsVisible);

        banner.Activate();
        Assert.True(banner.IsVisible);
    }
}
