using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;

namespace Market.Infrastructure.Tests.Catalog;

public class CartLineCalculatorTests
{
    private static Seller CreateSeller() =>
        new(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

    private static Category CreateCategory() =>
        new(Slug.Create("podshipniki"), "Подшипники", 1);

    private static Product CreateProduct(
        Seller? seller = null, long priceKopecks = 15000, int stockQuantity = 3, bool active = true)
    {
        var product = new Product(
            Slug.Create("bearing-608"), seller ?? CreateSeller(), CreateCategory(),
            "Подшипник 608", "SKU-608", "Краткое описание", "<p>Описание</p>", priceKopecks, stockQuantity);
        if (!active)
        {
            product.Deactivate();
        }

        return product;
    }

    // Product.Id — не наш setter, а EF Core при сохранении: в этих тестах товар никогда
    // не сохраняется, поэтому ключ словаря задаётся явно, тем же приёмом, каким его строит
    // CartPricingService.CalculateAsync из результата ToDictionaryAsync(p => p.Id, ...).
    private static IReadOnlyDictionary<int, Product> Index(params (int Id, Product Product)[] products) =>
        products.ToDictionary(p => p.Id, p => p.Product);

    private static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>> NoPromotions =
        new Dictionary<int, IReadOnlyCollection<Promotion>>();

    private static CartSummary Calculate(
        IReadOnlyList<CartLineRequest> requests, IReadOnlyDictionary<int, Product> productsById,
        IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>>? promotions = null) =>
        CartLineCalculator.Calculate(requests, productsById, promotions ?? NoPromotions, NowUtc);

    [Fact]
    public void Calculate_Line_CarriesSellerPaymentAndDeliveryTerms()
    {
        var product = CreateProduct();
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.Equal("Наличными", line.SellerPaymentTerms);
        Assert.Equal("Курьером", line.SellerDeliveryTerms);
    }

    [Fact]
    public void Calculate_TwoUnits_TotalFromServerPriceNotClient()
    {
        var product = CreateProduct(priceKopecks: 15000);
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 2);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.Equal(15000, line.UnitKopecks);
        Assert.Equal(30000, line.TotalKopecks);
        Assert.Equal(30000, summary.TotalKopecks);
        Assert.Equal(30000, summary.AvailableTotalKopecks);
    }

    [Fact]
    public void Calculate_UnknownProductId_LineOmitted()
    {
        var product = CreateProduct();
        var request = new CartLineRequest(ProductId: 999, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        Assert.Empty(summary.Lines);
        Assert.Equal(0, summary.TotalKopecks);
    }

    [Fact]
    public void Calculate_InactiveProduct_UnavailableWithReasonAndExcludedFromAvailableTotal()
    {
        var product = CreateProduct(active: false);
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.False(line.Available);
        Assert.Equal("Товар снят с продажи", line.Reason);
        Assert.Equal(0, summary.AvailableTotalKopecks);
        Assert.True(summary.TotalKopecks > 0);
    }

    [Fact]
    public void Calculate_SellerBlocked_Unavailable()
    {
        var seller = CreateSeller();
        seller.Block();
        var product = CreateProduct(seller);
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.False(line.Available);
        Assert.Equal("Продавец сейчас недоступен", line.Reason);
    }

    [Fact]
    public void Calculate_VariantIdNotOnProduct_UnavailableAsRemoved()
    {
        var product = CreateProduct();
        var request = new CartLineRequest(ProductId: 1, VariantId: 12345, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.False(line.Available);
        Assert.Equal("Этот вариант больше недоступен", line.Reason);
        Assert.Equal(product.PriceKopecks, line.UnitKopecks);
        Assert.Equal(12345, line.VariantId);
    }

    [Fact]
    public void Calculate_ZeroStock_Unavailable()
    {
        var product = CreateProduct(stockQuantity: 0);
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.False(line.Available);
        Assert.Equal("Нет в наличии", line.Reason);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(500, 99)]
    public void Calculate_QuantityOutsideRange_Clamped(int requested, int expected)
    {
        var product = CreateProduct();
        var request = new CartLineRequest(ProductId: 1, VariantId: null, requested);

        var summary = Calculate([request], Index((1, product)));

        Assert.Equal(expected, Assert.Single(summary.Lines).Quantity);
    }

    [Fact]
    public void Calculate_NamedVariant_UsesVariantNameNotProductName()
    {
        var product = CreateProduct();
        var variant = product.AddVariant("V1", "Красный", 20000, 5);
        var request = new CartLineRequest(ProductId: 1, variant.Id, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        Assert.Equal("Красный", Assert.Single(summary.Lines).VariantName);
    }

    [Fact]
    public void Calculate_MixOfAvailableAndUnavailable_AvailableTotalCountsOnlyAvailable()
    {
        var available = CreateProduct(priceKopecks: 10000, stockQuantity: 1);
        var unavailable = CreateProduct(active: false, priceKopecks: 5000);
        var requests = new[]
        {
            new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1),
            new CartLineRequest(ProductId: 2, VariantId: null, Quantity: 1),
        };

        var summary = Calculate(requests, Index((1, available), (2, unavailable)));

        Assert.Equal(2, summary.Lines.Count);
        Assert.Equal(15000, summary.TotalKopecks);
        Assert.Equal(10000, summary.AvailableTotalKopecks);
    }

    [Fact]
    public void Calculate_ActivePromotion_AppliesDiscountToUnitAndListPrice()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var promotion = new Promotion(
            sellerId: 1, "Скидка 10%", NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 10);
        var promotions = new Dictionary<int, IReadOnlyCollection<Promotion>> { [1] = [promotion] };
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 2);

        var summary = Calculate([request], Index((1, product)), promotions);

        var line = Assert.Single(summary.Lines);
        Assert.Equal(10000, line.ListPriceKopecks);
        Assert.Equal(1000, line.DiscountKopecks);
        Assert.Equal(9000, line.UnitKopecks);
        Assert.Equal(18000, line.TotalKopecks);
    }

    [Fact]
    public void Calculate_ExpiredPromotion_NoDiscount()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var promotion = new Promotion(
            sellerId: 1, "Была скидка", NowUtc.AddDays(-10), NowUtc.AddDays(-1), DiscountType.Percent, 50);
        var promotions = new Dictionary<int, IReadOnlyCollection<Promotion>> { [1] = [promotion] };
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)), promotions);

        var line = Assert.Single(summary.Lines);
        Assert.Equal(0, line.DiscountKopecks);
        Assert.Equal(10000, line.UnitKopecks);
    }

    [Fact]
    public void Calculate_MadeToOrderWithZeroStock_LineAvailableWithLeadTimeNote()
    {
        var product = CreateProduct(stockQuantity: 0);
        product.SetAvailability(AvailabilityMode.MadeToOrder, 45);
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.True(line.Available);
        Assert.Null(line.Reason);
        Assert.Equal("Под заказ · изготовление 45 дн.", line.AvailabilityNote);
        Assert.Equal(15000, summary.AvailableTotalKopecks);
    }

    [Fact]
    public void Calculate_InStockWithZeroStock_LineUnavailable()
    {
        var product = CreateProduct(stockQuantity: 0);
        var request = new CartLineRequest(ProductId: 1, VariantId: null, Quantity: 1);

        var summary = Calculate([request], Index((1, product)));

        var line = Assert.Single(summary.Lines);
        Assert.False(line.Available);
        Assert.Equal("Нет в наличии", line.Reason);
    }
}
