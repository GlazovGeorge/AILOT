namespace Market.Domain.Tests;

public class InfoPageTests
{
    [Fact]
    public void Constructor_ValidData_CreatesActivePage()
    {
        var page = new InfoPage(Slug.Create("dostavka"), "Доставка", "<p>Текст</p>");

        Assert.True(page.IsActive);
        Assert.Equal("dostavka", page.Slug.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => new InfoPage(Slug.Create("dostavka"), title, "текст"));
    }

    [Fact]
    public void UpdateContent_ValidData_UpdatesFields()
    {
        var page = new InfoPage(Slug.Create("dostavka"), "Доставка", "старый текст");

        page.UpdateContent("Доставка и оплата", "новый текст");

        Assert.Equal("Доставка и оплата", page.Title);
        Assert.Equal("новый текст", page.Content);
    }

    [Fact]
    public void Deactivate_ThenActivate_RoundTripsIsActive()
    {
        var page = new InfoPage(Slug.Create("dostavka"), "Доставка", "текст");

        page.Deactivate();
        Assert.False(page.IsActive);

        page.Activate();
        Assert.True(page.IsActive);
    }
}
