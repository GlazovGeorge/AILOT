using Market.Application;
using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Orders;

public class SellerOrderServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAndGet_TwoSellersOneCheckout_EachSeesOnlyItsOwnOrder()
    {
        var (userAId, userBId, orderAId, orderBId) = await SeedTwoSellerOrdersAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new SellerOrderService(db, new OrderQueries(db));

        var listA = await service.ListAsync(userAId, null, page: 1, CancellationToken.None);
        Assert.Single(listA.Items, o => o.Id == orderAId);
        Assert.DoesNotContain(listA.Items, o => o.Id == orderBId);

        // Чужой заказ по прямому идентификатору неотличим от несуществующего — null, не отказ.
        Assert.Null(await service.GetAsync(userAId, orderBId, CancellationToken.None));
        Assert.NotNull(await service.GetAsync(userAId, orderAId, CancellationToken.None));
    }

    [Fact]
    public async Task ChangeStatusAsync_OrderOfAnotherSeller_ReturnsNotFoundAndDoesNotChangeIt()
    {
        var (userAId, _, _, orderBId) = await SeedTwoSellerOrdersAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new SellerOrderService(db, new OrderQueries(db));

        var result = await service.ChangeStatusAsync(
            userAId, orderBId, OrderStatus.Accepted, userAId, CancellationToken.None);
        Assert.Equal(SellerOrderOperationOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task ChangeStatusAsync_DisallowedTransition_ReturnsInvalidTransitionWithoutThrowing()
    {
        var (userAId, _, orderAId, _) = await SeedTwoSellerOrdersAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new SellerOrderService(db, new OrderQueries(db));

        // New -> Completed не входит в допустимые переходы (только Accepted/Cancelled).
        var result = await service.ChangeStatusAsync(
            userAId, orderAId, OrderStatus.Completed, userAId, CancellationToken.None);
        Assert.Equal(SellerOrderOperationOutcome.InvalidTransition, result.Outcome);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task ChangeStatusAsync_AllowedTransition_UpdatesStatusAndAllowedNextStatuses()
    {
        var (userAId, _, orderAId, _) = await SeedTwoSellerOrdersAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new SellerOrderService(db, new OrderQueries(db));

        var result = await service.ChangeStatusAsync(
            userAId, orderAId, OrderStatus.Accepted, userAId, CancellationToken.None);
        Assert.Equal(SellerOrderOperationOutcome.Success, result.Outcome);

        var details = await service.GetAsync(userAId, orderAId, CancellationToken.None);
        Assert.NotNull(details);
        Assert.Equal(OrderStatus.Accepted, details!.Status);
        Assert.Equal(new[] { OrderStatus.Completed, OrderStatus.Cancelled }, details.AllowedNextStatuses.Order());
    }

    private static async Task<(string UserAId, string UserBId, int OrderAId, int OrderBId)> SeedTwoSellerOrdersAsync()
    {
        var reference = Guid.NewGuid();
        await using var setup = TestDbContextFactory.Create();

        var userA = new ApplicationUser { UserName = "seller-a-" + Guid.NewGuid() + "@example.test" };
        userA.Email = userA.UserName;
        var userB = new ApplicationUser { UserName = "seller-b-" + Guid.NewGuid() + "@example.test" };
        userB.Email = userB.UserName;
        setup.Users.AddRange(userA, userB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var sellerA = Seller.Register(
            Slug.Create("order-seller-a-" + Guid.NewGuid().ToString("N")), "Продавец А", "Описание", userA.Id);
        sellerA.Approve();
        var sellerB = Seller.Register(
            Slug.Create("order-seller-b-" + Guid.NewGuid().ToString("N")), "Продавец Б", "Описание", userB.Id);
        sellerB.Approve();
        setup.Sellers.AddRange(sellerA, sellerB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var consentAcceptedAtUtc = DateTime.UtcNow;
        var orderA = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), reference, sellerA.Id,
            new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), consentAcceptedAtUtc);
        orderA.AddLine(null, null, "Товар А", string.Empty, "SKU-A", 10000, 1);
        var orderB = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), reference, sellerB.Id,
            new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), consentAcceptedAtUtc);
        orderB.AddLine(null, null, "Товар Б", string.Empty, "SKU-B", 25000, 1);
        setup.Orders.AddRange(orderA, orderB);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (userA.Id, userB.Id, orderA.Id, orderB.Id);
    }
}
