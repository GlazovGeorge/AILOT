using Market.Application;
using Market.Domain;
using Market.Infrastructure.Orders;

namespace Market.Infrastructure.Tests.Orders;

public class CheckoutCalculatorTests
{
    // CheckoutCalculator работает со сводкой, уже посчитанной ICartPricingService, — строится
    // здесь напрямую из CartLine, без Product/Seller: SellerId, в отличие от SellerName,
    // домен заполняет только при сохранении в БД (нет своего сеттера в конструкторе Product),
    // а тестируемая логика делит именно по SellerId.
    private static CartLine Line(
        int productId, int sellerId, string sellerName, long unitKopecks = 10000, int quantity = 1,
        bool available = true, string? reason = null) =>
        new(
            productId, VariantId: null, ProductName: $"Товар {productId}", VariantName: null, Sku: $"SKU-{productId}",
            ProductSlug: Slug.Create($"product-{productId}"), MainImage: null, UnitKopecks: unitKopecks,
            ListPriceKopecks: unitKopecks, DiscountKopecks: 0,
            Quantity: quantity, TotalKopecks: available ? unitKopecks * quantity : 0, SellerId: sellerId,
            SellerName: sellerName, SellerSlug: Slug.Create($"seller-{sellerId}"), Available: available, Reason: reason);

    private static CartSummary Summary(params CartLine[] lines) =>
        new(lines, lines.Sum(l => l.TotalKopecks), lines.Where(l => l.Available).Sum(l => l.TotalKopecks));

    [Fact]
    public void Reconcile_AllAvailable_CanPlaceWithoutMessages()
    {
        var line = Line(1, sellerId: 1, sellerName: "Продавец", unitKopecks: 15000, quantity: 2);
        var summary = Summary(line);
        var requests = new[] { new CartLineRequest(1, null, 2) };

        var result = CheckoutCalculator.Reconcile(requests, summary);

        Assert.True(result.CanPlace);
        Assert.Empty(result.Messages);
        Assert.Equal(30000, result.AvailableTotalKopecks);
    }

    [Fact]
    public void Reconcile_ProductDeactivatedBetweenOpenAndSubmit_RejectsWithReason()
    {
        var line = Line(1, sellerId: 1, sellerName: "Продавец", available: false, reason: "Товар снят с продажи");
        var summary = Summary(line);
        var requests = new[] { new CartLineRequest(1, null, 1) };

        var result = CheckoutCalculator.Reconcile(requests, summary);

        Assert.False(result.CanPlace);
        var message = Assert.Single(result.Messages);
        Assert.Contains("Товар снят с продажи", message);
    }

    [Fact]
    public void Reconcile_ProductGoneFromCatalog_RejectsWithGenericMessage()
    {
        var summary = Summary(); // CartPricingService не включает в ответ товар, которого нет в БД.
        var requests = new[] { new CartLineRequest(1, null, 1) };

        var result = CheckoutCalculator.Reconcile(requests, summary);

        Assert.False(result.CanPlace);
        Assert.Single(result.Messages);
    }

    [Fact]
    public void Reconcile_OneOfSeveralLinesUnavailable_RejectsWholeCheckout()
    {
        var available = Line(1, sellerId: 1, sellerName: "Продавец А");
        var unavailable = Line(2, sellerId: 2, sellerName: "Продавец Б", available: false, reason: "Нет в наличии");
        var summary = Summary(available, unavailable);
        var requests = new[] { new CartLineRequest(1, null, 1), new CartLineRequest(2, null, 1) };

        var result = CheckoutCalculator.Reconcile(requests, summary);

        Assert.False(result.CanPlace);
        Assert.Single(result.Messages);
    }

    [Fact]
    public void GroupBySeller_TwoSellers_SplitsIntoTwoGroupsWithCorrectTotals()
    {
        var lineA = Line(1, sellerId: 1, sellerName: "Продавец А", unitKopecks: 10000, quantity: 1);
        var lineB = Line(2, sellerId: 2, sellerName: "Продавец Б", unitKopecks: 20000, quantity: 2);
        var summary = Summary(lineA, lineB);

        var groups = CheckoutCalculator.GroupBySeller(summary);

        Assert.Equal(2, groups.Count);
        var groupA = Assert.Single(groups, g => g.Key == 1);
        var groupB = Assert.Single(groups, g => g.Key == 2);
        Assert.Equal(10000, Assert.Single(groupA).TotalKopecks);
        Assert.Equal(40000, Assert.Single(groupB).TotalKopecks);
    }

    [Fact]
    public void GroupBySeller_ExcludesUnavailableLines()
    {
        var available = Line(1, sellerId: 1, sellerName: "Продавец");
        var unavailable = Line(2, sellerId: 1, sellerName: "Продавец", available: false, reason: "Нет в наличии");
        var summary = Summary(available, unavailable);

        var groups = CheckoutCalculator.GroupBySeller(summary);

        var group = Assert.Single(groups);
        Assert.Single(group);
    }

    [Fact]
    public void GroupBySeller_SameSellerTwoLines_OneGroupWithBoth()
    {
        var lineA = Line(1, sellerId: 1, sellerName: "Продавец", unitKopecks: 10000);
        var lineB = Line(2, sellerId: 1, sellerName: "Продавец", unitKopecks: 20000);
        var summary = Summary(lineA, lineB);

        var groups = CheckoutCalculator.GroupBySeller(summary);

        var group = Assert.Single(groups);
        Assert.Equal(2, group.Count());
    }
}
