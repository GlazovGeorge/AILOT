namespace Market.Domain.Tests;

public class OrderTests
{
    private static CustomerContact CreateContact() =>
        new("Иван Иванов", "+7 900 000-00-00", "ivan@example.com", "Позвоните после обеда");

    private static Order CreateOrder() =>
        new("ЗК-1000", Guid.NewGuid(), sellerId: 1, CreateContact(), DateTime.UtcNow);

    [Fact]
    public void Constructor_ValidData_CreatesNewOrderWithInitialHistory()
    {
        var order = CreateOrder();

        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Empty(order.Lines);
        Assert.Equal(0, order.TotalKopecks);

        var entry = Assert.Single(order.StatusHistory);
        Assert.Null(entry.FromStatus);
        Assert.Equal(OrderStatus.New, entry.ToStatus);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyNumber_Throws(string number)
    {
        Assert.Throws<ArgumentException>(() => new Order(number, Guid.NewGuid(), 1, CreateContact(), DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_EmptyCheckoutReference_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Order("ЗК-1000", Guid.Empty, 1, CreateContact(), DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_NonPositiveSellerId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Order("ЗК-1000", Guid.NewGuid(), 0, CreateContact(), DateTime.UtcNow));
    }

    [Fact]
    public void AddLine_ThreeLines_TotalKopecksSumsAllLines()
    {
        var order = CreateOrder();

        order.AddLine(productId: 1, productVariantId: null, "Подшипник 608", "", "SKU-608", 15000, 2);
        order.AddLine(productId: 2, productVariantId: null, "Подшипник 609", "", "SKU-609", 20000, 1);
        order.AddLine(productId: 3, productVariantId: 30, "Ремень", "Длинный", "SKU-BELT-L", 50000, 3);

        Assert.Equal(3, order.Lines.Count);
        Assert.Equal(15000L * 2 + 20000L + 50000L * 3, order.TotalKopecks);
    }

    [Fact]
    public void AddLine_ComputesLineTotalFromUnitPriceAndQuantity()
    {
        var order = CreateOrder();

        var line = order.AddLine(1, null, "Подшипник 608", "", "SKU-608", 15000, 3);

        Assert.Equal(45000, line.TotalKopecks);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AddLine_EmptyProductName_Throws(string productName)
    {
        var order = CreateOrder();

        Assert.Throws<ArgumentException>(() => order.AddLine(1, null, productName, "", "SKU-608", 15000, 1));
    }

    [Fact]
    public void AddLine_NonPositiveQuantity_Throws()
    {
        var order = CreateOrder();

        Assert.Throws<ArgumentException>(() => order.AddLine(1, null, "Подшипник 608", "", "SKU-608", 15000, 0));
    }

    [Fact]
    public void AddLine_NegativePrice_Throws()
    {
        var order = CreateOrder();

        Assert.Throws<ArgumentException>(() => order.AddLine(1, null, "Подшипник 608", "", "SKU-608", -1, 1));
    }

    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.Accepted)]
    [InlineData(OrderStatus.New, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Accepted, OrderStatus.Completed)]
    [InlineData(OrderStatus.Accepted, OrderStatus.Cancelled)]
    public void ChangeStatus_AllowedTransition_Succeeds(OrderStatus from, OrderStatus to)
    {
        var order = CreateOrder();
        if (from != OrderStatus.New)
        {
            order.ChangeStatus(from, changedByUserId: null);
        }

        order.ChangeStatus(to, changedByUserId: "seller-1");

        Assert.Equal(to, order.Status);
    }

    [Fact]
    public void ChangeStatus_CompletedToNew_Throws()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Accepted, changedByUserId: null);
        order.ChangeStatus(OrderStatus.Completed, changedByUserId: null);

        Assert.Throws<InvalidOperationException>(() => order.ChangeStatus(OrderStatus.New, changedByUserId: null));
    }

    [Fact]
    public void ChangeStatus_CancelledToAccepted_Throws()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Cancelled, changedByUserId: null);

        Assert.Throws<InvalidOperationException>(() => order.ChangeStatus(OrderStatus.Accepted, changedByUserId: null));
    }

    [Theory]
    [InlineData(OrderStatus.New, new[] { OrderStatus.Accepted, OrderStatus.Cancelled })]
    [InlineData(OrderStatus.Accepted, new[] { OrderStatus.Completed, OrderStatus.Cancelled })]
    [InlineData(OrderStatus.Completed, new OrderStatus[0])]
    [InlineData(OrderStatus.Cancelled, new OrderStatus[0])]
    public void AllowedNextStatuses_MatchesChangeStatusTransitions(OrderStatus from, OrderStatus[] expected)
    {
        var order = CreateOrder();
        if (from is OrderStatus.Accepted or OrderStatus.Completed)
        {
            order.ChangeStatus(OrderStatus.Accepted, changedByUserId: null);
        }

        if (from is OrderStatus.Completed or OrderStatus.Cancelled)
        {
            order.ChangeStatus(from, changedByUserId: null);
        }

        Assert.Equal(expected.ToHashSet(), order.AllowedNextStatuses.ToHashSet());
    }

    [Fact]
    public void ChangeStatus_RecordsHistoryEntryWithPreviousStatus()
    {
        var order = CreateOrder();

        order.ChangeStatus(OrderStatus.Accepted, changedByUserId: "seller-1");

        Assert.Equal(2, order.StatusHistory.Count);
        var last = order.StatusHistory.Last();
        Assert.Equal(OrderStatus.New, last.FromStatus);
        Assert.Equal(OrderStatus.Accepted, last.ToStatus);
        Assert.Equal("seller-1", last.ChangedByUserId);
    }

    [Fact]
    public void CustomerId_NewOrder_IsNull()
    {
        var order = CreateOrder();

        Assert.Null(order.CustomerId);
    }

    [Fact]
    public void AttachCustomer_SetsCustomerId()
    {
        var order = CreateOrder();

        order.AttachCustomer(42);

        Assert.Equal(42, order.CustomerId);
    }
}
