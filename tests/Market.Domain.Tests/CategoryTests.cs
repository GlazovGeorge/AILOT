namespace Market.Domain.Tests;

public class CategoryTests
{
    [Fact]
    public void Constructor_ValidData_CreatesCategory()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        Assert.Equal("podshipniki", category.Slug.Value);
        Assert.Equal(1, category.DisplayOrder);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Category(Slug.Create("podshipniki"), name, 1));
    }

    [Fact]
    public void Constructor_NegativeDisplayOrder_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Category(Slug.Create("podshipniki"), "Подшипники", -1));
    }

    [Fact]
    public void UpdateDetails_ValidData_UpdatesNameAndOrder()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        category.UpdateDetails("Подшипники и втулки", 2);

        Assert.Equal("Подшипники и втулки", category.Name);
        Assert.Equal(2, category.DisplayOrder);
    }

    [Fact]
    public void UpdateDetails_NegativeDisplayOrder_Throws()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        Assert.Throws<ArgumentException>(() => category.UpdateDetails("Подшипники", -1));
    }

    [Fact]
    public void Constructor_NewCategory_IsActiveByDefault()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        Assert.True(category.IsActive);
    }

    [Fact]
    public void Deactivate_ThenActivate_RoundTripsIsActive()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        category.Deactivate();
        Assert.False(category.IsActive);

        category.Activate();
        Assert.True(category.IsActive);
    }

    [Fact]
    public void ChangeSlug_ValidSlug_UpdatesSlug()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        category.ChangeSlug(Slug.Create("podshipniki-i-vtulki"));

        Assert.Equal("podshipniki-i-vtulki", category.Slug.Value);
    }

    [Fact]
    public void ChangeSlug_Null_Throws()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        Assert.Throws<ArgumentNullException>(() => category.ChangeSlug(null!));
    }

    [Fact]
    public void SetParent_ValidParent_SetsParentAndParentId()
    {
        var parent = new Category(Slug.Create("tehnika"), "Техника", 0);
        var child = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        child.SetParent(parent);

        Assert.Same(parent, child.Parent);
    }

    [Fact]
    public void SetParent_Null_ClearsParent()
    {
        var parent = new Category(Slug.Create("tehnika"), "Техника", 0);
        var child = new Category(Slug.Create("podshipniki"), "Подшипники", 1);
        child.SetParent(parent);

        child.SetParent(null);

        Assert.Null(child.Parent);
        Assert.Null(child.ParentId);
    }

    [Fact]
    public void SetParent_Itself_Throws()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        Assert.Throws<InvalidOperationException>(() => category.SetParent(category));
    }

    [Fact]
    public void SetDisplayOrder_ValidValue_UpdatesOrderOnly()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        category.SetDisplayOrder(5);

        Assert.Equal(5, category.DisplayOrder);
        Assert.Equal("Подшипники", category.Name);
    }

    [Fact]
    public void SetDisplayOrder_Negative_Throws()
    {
        var category = new Category(Slug.Create("podshipniki"), "Подшипники", 1);

        Assert.Throws<ArgumentException>(() => category.SetDisplayOrder(-1));
    }
}
