namespace Market.Domain;

/// <summary>
/// Вариант товара (например, размер или комплектация). Создаётся только через
/// <see cref="Product.AddVariant"/> — товар владеет жизненным циклом своих вариантов.
/// </summary>
public sealed class ProductVariant
{
    private ProductVariant()
    {
    }

    internal ProductVariant(Product product, string code, string name, long priceKopecks, int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Код варианта не может быть пустым.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название варианта не может быть пустым.", nameof(name));
        }

        if (priceKopecks < 0)
        {
            throw new ArgumentException("Цена не может быть отрицательной.", nameof(priceKopecks));
        }

        if (stockQuantity < 0)
        {
            throw new ArgumentException("Остаток не может быть отрицательным.", nameof(stockQuantity));
        }

        Product = product ?? throw new ArgumentNullException(nameof(product));
        Code = code;
        Name = name;
        PriceKopecks = priceKopecks;
        StockQuantity = stockQuantity;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор товара-владельца.</summary>
    public int ProductId { get; private set; }

    /// <summary>Товар, которому принадлежит вариант.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Код варианта (артикул модификации).</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Название варианта.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Цена в копейках.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Остаток на складе.</summary>
    public int StockQuantity { get; private set; }

    internal void UpdateDetails(string name, long priceKopecks, int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название варианта не может быть пустым.", nameof(name));
        }

        if (priceKopecks < 0)
        {
            throw new ArgumentException("Цена не может быть отрицательной.", nameof(priceKopecks));
        }

        if (stockQuantity < 0)
        {
            throw new ArgumentException("Остаток не может быть отрицательным.", nameof(stockQuantity));
        }

        Name = name;
        PriceKopecks = priceKopecks;
        StockQuantity = stockQuantity;
    }
}
