using Market.Domain;
using Market.Web.Formatting;

namespace Market.Web.Tests.Formatting;

public class AvailabilityLabelTests
{
    [Fact]
    public void Icon_InStock_IsInStock()
    {
        var product = MakeProduct(stockQuantity: 3);

        Assert.Equal("in-stock", AvailabilityLabel.Icon(product));
    }

    [Fact]
    public void Icon_NoStock_IsOutOfStock()
    {
        var product = MakeProduct(stockQuantity: 0);

        Assert.Equal("out-of-stock", AvailabilityLabel.Icon(product));
    }

    /// <summary>
    /// Под заказ товар заказывается и без остатка — знак у него свой, а не «в наличии»
    /// и не «нет»: иначе покупатель различал бы эти состояния только по слову.
    /// </summary>
    [Fact]
    public void Icon_MadeToOrderWithoutStock_IsMadeToOrder()
    {
        var product = MakeProduct(stockQuantity: 0);
        product.SetAvailability(AvailabilityMode.MadeToOrder, 14);

        Assert.Equal("made-to-order", AvailabilityLabel.Icon(product));
    }

    private static Product MakeProduct(int stockQuantity)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = new Category(Slug.Create("cat-" + suffix), "Категория", 0);
        var seller = new Seller(
            Slug.Create("seller-" + suffix), "Продавец", "Описание", "Наличные", "Курьером");

        return new Product(
            Slug.Create("prod-" + suffix), seller, category, "Товар " + suffix, "sku-" + suffix,
            "Кратко", "<p>Полно</p>", 10000, stockQuantity);
    }
}
