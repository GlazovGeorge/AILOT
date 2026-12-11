namespace Market.Domain.Tests;

public class PromotionTests
{
    private static readonly DateTime FromUtc = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ToUtc = new(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    private static Promotion CreatePromotion(
        DateTime? fromUtc = null, DateTime? toUtc = null, DiscountType type = DiscountType.Percent, long value = 10) =>
        new(sellerId: 1, "Акция", fromUtc ?? FromUtc, toUtc ?? ToUtc, type, value);

    private static Seller CreateSeller() =>
        new(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

    private static Category CreateCategory() =>
        new(Slug.Create("podshipniki"), "Подшипники", 1);

    private static Product CreateProduct(string slug = "bearing-608") =>
        new(
            Slug.Create(slug), CreateSeller(), CreateCategory(), "Подшипник 608", "SKU-608",
            "Краткое описание", "<p>Полное описание</p>", 10000, 3);

    [Fact]
    public void Constructor_ValidData_CreatesActivePromotion()
    {
        var promotion = CreatePromotion();

        Assert.True(promotion.IsActive);
        Assert.Empty(promotion.Products);
    }

    [Fact]
    public void Constructor_EmptyName_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Promotion(1, " ", FromUtc, ToUtc, DiscountType.Percent, 10));
    }

    [Fact]
    public void Constructor_ToBeforeFrom_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreatePromotion(fromUtc: ToUtc, toUtc: FromUtc));
    }

    [Fact]
    public void Constructor_NegativeValue_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreatePromotion(value: -1));
    }

    [Fact]
    public void Constructor_PercentOver100_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreatePromotion(type: DiscountType.Percent, value: 101));
    }

    [Fact]
    public void Constructor_AmountOver100_DoesNotThrow()
    {
        var promotion = CreatePromotion(type: DiscountType.Amount, value: 500000);

        Assert.Equal(500000, promotion.Value);
    }

    [Theory]
    [InlineData(-1, 1, true)]
    [InlineData(1, 2, false)]
    [InlineData(-2, -1, false)]
    public void IsActiveAt_WithinOrOutsidePeriod_ReflectsPeriod(int fromOffsetDays, int toOffsetDays, bool expected)
    {
        var now = new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
        var promotion = CreatePromotion(now.AddDays(fromOffsetDays), now.AddDays(toOffsetDays));

        Assert.Equal(expected, promotion.IsActiveAt(now));
    }

    [Fact]
    public void IsActiveAt_DeactivatedWithinPeriod_False()
    {
        var now = new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
        var promotion = CreatePromotion(now.AddDays(-1), now.AddDays(1));
        promotion.Deactivate();

        Assert.False(promotion.IsActiveAt(now));
    }

    [Fact]
    public void CalculateDiscount_Percent_ComputesShareOfPrice()
    {
        var promotion = CreatePromotion(type: DiscountType.Percent, value: 25);

        Assert.Equal(2500, promotion.CalculateDiscount(10000));
    }

    [Fact]
    public void CalculateDiscount_AmountExceedingPrice_ClampedToPrice()
    {
        var promotion = CreatePromotion(type: DiscountType.Amount, value: 50000);

        Assert.Equal(10000, promotion.CalculateDiscount(10000));
    }

    [Fact]
    public void AddProduct_NewProduct_Added()
    {
        var promotion = CreatePromotion();
        var product = CreateProduct();

        var item = promotion.AddProduct(product);

        Assert.Same(product, item.Product);
        Assert.Single(promotion.Products);
    }

    [Fact]
    public void AddProduct_SameProductTwice_Throws()
    {
        var promotion = CreatePromotion();
        var product = CreateProduct();
        promotion.AddProduct(product);

        Assert.Throws<InvalidOperationException>(() => promotion.AddProduct(product));
    }

    // Скидка, не меньшая цены товара, сделала бы его бесплатным — товар в такую акцию не попадает.
    [Theory]
    [InlineData(DiscountType.Amount, 10000)]
    [InlineData(DiscountType.Amount, 50000)]
    [InlineData(DiscountType.Percent, 100)]
    public void AddProduct_DiscountNotBelowPrice_Throws(DiscountType type, long value)
    {
        var promotion = CreatePromotion(type: type, value: value);

        Assert.Throws<InvalidOperationException>(() => promotion.AddProduct(CreateProduct()));
        Assert.Empty(promotion.Products);
    }

    [Fact]
    public void AddProduct_AmountBelowPrice_Added()
    {
        var promotion = CreatePromotion(type: DiscountType.Amount, value: 9999);

        promotion.AddProduct(CreateProduct());

        Assert.Single(promotion.Products);
    }

    [Fact]
    public void UpdateDetails_AmountNotBelowPriceOfAddedProduct_ThrowsAndLeavesUnchanged()
    {
        var promotion = CreatePromotion(type: DiscountType.Amount, value: 1000);
        promotion.AddProduct(CreateProduct());

        Assert.Throws<ArgumentException>(() => promotion.UpdateDetails("Акция", FromUtc, ToUtc, DiscountType.Amount, 10000));
        Assert.Equal(1000, promotion.Value);
    }

    [Fact]
    public void UpdateDetails_AmountBelowPriceOfAddedProduct_Updates()
    {
        var promotion = CreatePromotion(type: DiscountType.Amount, value: 1000);
        promotion.AddProduct(CreateProduct());

        promotion.UpdateDetails("Акция", FromUtc, ToUtc, DiscountType.Amount, 9999);

        Assert.Equal(9999, promotion.Value);
    }

    [Fact]
    public void RemoveProduct_Existing_Removed()
    {
        var promotion = CreatePromotion();
        var product = CreateProduct();
        var item = promotion.AddProduct(product);

        promotion.RemoveProduct(item);

        Assert.Empty(promotion.Products);
    }

    [Fact]
    public void UpdateDetails_ToBeforeFrom_ThrowsAndLeavesUnchanged()
    {
        var promotion = CreatePromotion();

        Assert.Throws<ArgumentException>(() => promotion.UpdateDetails("Акция", ToUtc, FromUtc, DiscountType.Percent, 10));
        Assert.Equal(FromUtc, promotion.FromUtc);
    }
}
