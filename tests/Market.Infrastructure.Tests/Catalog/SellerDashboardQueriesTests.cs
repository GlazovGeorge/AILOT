using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class SellerDashboardQueriesTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetAsync_CountsOrdersProductsAndReviewsForOwnSellerOnly()
    {
        var userId = "user-" + Guid.NewGuid();
        var suffix = Guid.NewGuid().ToString("N");

        int sellerId;
        await using (var setup = TestDbContextFactory.Create())
        {
            var seller = Seller.Register(Slug.Create("dash-" + suffix), "Продавец панели", "Описание", userId);
            seller.Approve();
            var otherSeller = new Seller(Slug.Create("dash-other-" + suffix), "Другой продавец", "Описание", "Наличные", "Курьером");
            var category = new Category(Slug.Create("dash-cat-" + suffix), "Категория", 0);
            setup.Sellers.AddRange(seller, otherSeller);
            setup.Categories.Add(category);
            await setup.SaveChangesAsync(CancellationToken.None);
            sellerId = seller.Id;

            // Два заказа разных статусов — новый и принятый.
            var newOrder = new Order(
                "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id,
                new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), DateTime.UtcNow);
            newOrder.AddLine(null, null, "Товар", string.Empty, "SKU", 10000, 1);
            setup.Orders.Add(newOrder);

            var acceptedOrder = new Order(
                "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id,
                new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), DateTime.UtcNow);
            acceptedOrder.AddLine(null, null, "Товар", string.Empty, "SKU", 10000, 1);
            setup.Orders.Add(acceptedOrder);

            // Заказ чужого продавца — не должен попасть в счёт.
            var otherOrder = new Order(
                "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), otherSeller.Id,
                new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), DateTime.UtcNow);
            otherOrder.AddLine(null, null, "Товар", string.Empty, "SKU", 10000, 1);
            setup.Orders.Add(otherOrder);
            await setup.SaveChangesAsync(CancellationToken.None);

            acceptedOrder.ChangeStatus(OrderStatus.Accepted, null);
            await setup.SaveChangesAsync(CancellationToken.None);

            // Товары: один активный с фото, один скрытый владельцем, один без фото.
            var withPhoto = new Product(
                Slug.Create("dash-p1-" + suffix), seller, category, "Товар с фото", "SKU-1", "Кратко", "<p>Полно</p>", 10000, 5);
            withPhoto.AddImage(0, "/i/dash/1.webp", 800, 600);

            var hidden = new Product(
                Slug.Create("dash-p2-" + suffix), seller, category, "Скрытый товар", "SKU-2", "Кратко", "<p>Полно</p>", 10000, 5);
            hidden.AddImage(0, "/i/dash/2.webp", 800, 600);
            hidden.HideByOwner("проверка панели");

            var withoutPhoto = new Product(
                Slug.Create("dash-p3-" + suffix), seller, category, "Товар без фото", "SKU-3", "Кратко", "<p>Полно</p>", 10000, 5);

            var otherProduct = new Product(
                Slug.Create("dash-p4-" + suffix), otherSeller, category, "Чужой товар", "SKU-4", "Кратко", "<p>Полно</p>", 10000, 5);

            setup.Products.AddRange(withPhoto, hidden, withoutPhoto, otherProduct);
            await setup.SaveChangesAsync(CancellationToken.None);

            // Отзыв на модерации на своём товаре, опубликованный отзыв (не считается), отзыв на чужом товаре (не считается).
            // Разные покупатели на один товар — у отзыва уникальный ключ (ProductId, CustomerId).
            var customer1 = new Customer("Покупатель 1", "reviewer1-" + suffix + "@example.test", null, string.Empty);
            var customer2 = new Customer("Покупатель 2", "reviewer2-" + suffix + "@example.test", null, string.Empty);
            var customer3 = new Customer("Покупатель 3", "reviewer3-" + suffix + "@example.test", null, string.Empty);
            setup.Customers.AddRange(customer1, customer2, customer3);
            await setup.SaveChangesAsync(CancellationToken.None);

            var pendingReview = new Review(withPhoto.Id, customer1.Id, customer1.Name, "Ждёт модерации");
            var publishedReview = new Review(withPhoto.Id, customer2.Id, customer2.Name, "Уже опубликован");
            publishedReview.Publish("owner");
            var otherProductReview = new Review(otherProduct.Id, customer3.Id, customer3.Name, "Отзыв на чужой товар");
            setup.Reviews.AddRange(pendingReview, publishedReview, otherProductReview);
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var queries = new SellerDashboardQueries(db);

        var dashboard = await queries.GetAsync(userId, CancellationToken.None);

        Assert.NotNull(dashboard);
        Assert.Equal(1, dashboard!.NewOrders);
        Assert.Equal(1, dashboard.AcceptedOrders);
        Assert.Equal(2, dashboard.ActiveProducts); // withPhoto + withoutPhoto, не hidden
        Assert.Equal(1, dashboard.HiddenByOwnerProducts);
        Assert.Equal(1, dashboard.PendingReviews);
        Assert.Equal(1, dashboard.ProductsWithoutPhoto);
    }

    [Fact]
    public async Task GetAsync_UserWithoutSeller_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var queries = new SellerDashboardQueries(db);

        var dashboard = await queries.GetAsync("no-such-user-" + Guid.NewGuid(), CancellationToken.None);

        Assert.Null(dashboard);
    }
}
