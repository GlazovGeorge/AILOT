namespace Market.Domain;

/// <summary>
/// Строка заказа — снимок товара на момент оформления, не ссылка. Создаётся только через
/// <see cref="Order.AddLine"/> — заказ владеет жизненным циклом своих строк.
/// </summary>
public sealed class OrderLine
{
    private OrderLine()
    {
    }

    internal OrderLine(
        Order order, int? productId, int? productVariantId, string productName, string variantName,
        string sku, long unitPriceKopecks, int quantity, long listPriceKopecks, long discountKopecks)
    {
        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new ArgumentException("Название товара в строке заказа не может быть пустым.", nameof(productName));
        }

        if (unitPriceKopecks < 0)
        {
            throw new ArgumentException("Цена строки заказа не может быть отрицательной.", nameof(unitPriceKopecks));
        }

        if (quantity <= 0)
        {
            throw new ArgumentException("Количество в строке заказа должно быть положительным.", nameof(quantity));
        }

        if (listPriceKopecks < 0)
        {
            throw new ArgumentException("Цена без скидки не может быть отрицательной.", nameof(listPriceKopecks));
        }

        if (discountKopecks < 0 || discountKopecks > listPriceKopecks)
        {
            throw new ArgumentException("Скидка не может быть отрицательной или больше цены без скидки.", nameof(discountKopecks));
        }

        Order = order ?? throw new ArgumentNullException(nameof(order));
        ProductId = productId;
        ProductVariantId = productVariantId;
        ProductName = productName;
        VariantName = variantName;
        Sku = sku;
        UnitPriceKopecks = unitPriceKopecks;
        Quantity = quantity;
        TotalKopecks = unitPriceKopecks * quantity;
        ListPriceKopecks = listPriceKopecks;
        DiscountKopecks = discountKopecks;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор заказа-владельца.</summary>
    public int OrderId { get; private set; }

    /// <summary>Заказ, которому принадлежит строка.</summary>
    public Order Order { get; private set; } = null!;

    /// <summary>
    /// Товар, из которого создана строка. <c>null</c>, если товар с тех пор удалён —
    /// строка переживает удаление своим снимком.
    /// </summary>
    public int? ProductId { get; private set; }

    /// <summary>Вариант, из которого создана строка. <c>null</c> — товар без вариантов либо вариант удалён.</summary>
    public int? ProductVariantId { get; private set; }

    /// <summary>Название товара на момент оформления.</summary>
    public string ProductName { get; private set; } = string.Empty;

    /// <summary>Название варианта на момент оформления. Пусто, если у товара не было варианта.</summary>
    public string VariantName { get; private set; } = string.Empty;

    /// <summary>Артикул на момент оформления.</summary>
    public string Sku { get; private set; } = string.Empty;

    /// <summary>Цена за единицу на момент оформления, в копейках.</summary>
    public long UnitPriceKopecks { get; private set; }

    /// <summary>Количество.</summary>
    public int Quantity { get; private set; }

    /// <summary>Сумма строки в копейках — <see cref="UnitPriceKopecks"/> × <see cref="Quantity"/>.</summary>
    public long TotalKopecks { get; private set; }

    /// <summary>
    /// Цена за единицу без скидки на момент оформления, в копейках — снимок наравне с
    /// <see cref="UnitPriceKopecks"/>. Равна ему, если скидка не действовала.
    /// </summary>
    public long ListPriceKopecks { get; private set; }

    /// <summary>Скидка за единицу на момент оформления, в копейках — <see cref="ListPriceKopecks"/> минус <see cref="UnitPriceKopecks"/>.</summary>
    public long DiscountKopecks { get; private set; }
}
