namespace Market.Domain.Tests;

public class CollectionTests
{
    private static int _nextProductId = 1;

    // Id — EF-генерируемый (private setter), у не сохранённого товара всегда 0: два разных
    // несохранённых товара в тесте иначе «равны» друг другу нулём для Collection.AddProduct
    // (сравнивает по Id). В реальной работе сервиса товары всегда уже сохранены — тестовый приём.
    private static Product CreateProduct(string suffix)
    {
        var product = new Product(
            Slug.Create("product-" + suffix), new Seller(Slug.Create("seller-" + suffix), "Продавец", "Описание", "Наличные", "Курьером"),
            new Category(Slug.Create("cat-" + suffix), "Категория", 0), "Товар " + suffix, "SKU-" + suffix,
            "Кратко", "<p>Полно</p>", 10000, 3);
        typeof(Product).GetProperty(nameof(Product.Id))!.SetValue(product, _nextProductId++);
        return product;
    }

    [Fact]
    public void Constructor_ValidName_CreatesVisibleCollection()
    {
        var collection = new Collection("Хиты продаж", 0);

        Assert.True(collection.IsVisible);
        Assert.Empty(collection.Products);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Collection(name, 0));
    }

    [Fact]
    public void AddProduct_ValidProduct_AppendsWithNextOrder()
    {
        var collection = new Collection("Подборка", 0);
        var first = collection.AddProduct(CreateProduct("a"));
        var second = collection.AddProduct(CreateProduct("b"));

        Assert.Equal(0, first.Order);
        Assert.Equal(1, second.Order);
    }

    [Fact]
    public void AddProduct_SameProductTwice_Throws()
    {
        var collection = new Collection("Подборка", 0);
        var product = CreateProduct("a");
        collection.AddProduct(product);

        Assert.Throws<InvalidOperationException>(() => collection.AddProduct(product));
    }

    [Fact]
    public void RemoveProduct_Existing_RemovesFromCollection()
    {
        var collection = new Collection("Подборка", 0);
        var item = collection.AddProduct(CreateProduct("a"));

        collection.RemoveProduct(item);

        Assert.Empty(collection.Products);
    }

    [Fact]
    public void RemoveProduct_FromAnotherCollection_Throws()
    {
        var collection = new Collection("Подборка", 0);
        var other = new Collection("Другая", 0);
        var foreignItem = other.AddProduct(CreateProduct("a"));

        Assert.Throws<InvalidOperationException>(() => collection.RemoveProduct(foreignItem));
    }

    [Fact]
    public void MoveProductUp_SecondProduct_SwapsOrderWithFirst()
    {
        var collection = new Collection("Подборка", 0);
        var first = collection.AddProduct(CreateProduct("a"));
        var second = collection.AddProduct(CreateProduct("b"));

        collection.MoveProductUp(second);

        Assert.Equal(0, second.Order);
        Assert.Equal(1, first.Order);
    }

    [Fact]
    public void MoveProductUp_FirstProduct_Throws()
    {
        var collection = new Collection("Подборка", 0);
        var first = collection.AddProduct(CreateProduct("a"));
        collection.AddProduct(CreateProduct("b"));

        Assert.Throws<InvalidOperationException>(() => collection.MoveProductUp(first));
    }

    [Fact]
    public void MoveProductDown_LastProduct_Throws()
    {
        var collection = new Collection("Подборка", 0);
        collection.AddProduct(CreateProduct("a"));
        var second = collection.AddProduct(CreateProduct("b"));

        Assert.Throws<InvalidOperationException>(() => collection.MoveProductDown(second));
    }

    [Fact]
    public void Rename_ValidName_UpdatesName()
    {
        var collection = new Collection("Старое имя", 0);

        collection.Rename("Новое имя");

        Assert.Equal("Новое имя", collection.Name);
    }

    [Fact]
    public void Activate_Deactivate_ToggleIsVisible()
    {
        var collection = new Collection("Подборка", 0);

        collection.Deactivate();
        Assert.False(collection.IsVisible);

        collection.Activate();
        Assert.True(collection.IsVisible);
    }
}
