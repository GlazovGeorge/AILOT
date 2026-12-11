namespace Market.Domain;

/// <summary>
/// Один товар в подборке — создаётся только через <see cref="Collection.AddProduct"/>, подборка
/// владеет жизненным циклом своих товаров.
/// </summary>
public sealed class CollectionProduct
{
    private CollectionProduct()
    {
    }

    internal CollectionProduct(Collection collection, Product product, int order)
    {
        Collection = collection ?? throw new ArgumentNullException(nameof(collection));
        Product = product ?? throw new ArgumentNullException(nameof(product));
        // Явно, не только через навигацию — иначе повтор-проверка Collection.AddProduct (сравнивает
        // по ProductId) не видит только что добавленный в эту же подборку товар до SaveChanges,
        // когда EF ещё не заполнил внешний ключ по навигации сам.
        ProductId = product.Id;
        Order = order;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор подборки-владельца.</summary>
    public int CollectionId { get; private set; }

    /// <summary>Подборка, которой принадлежит запись.</summary>
    public Collection Collection { get; private set; } = null!;

    /// <summary>Идентификатор товара.</summary>
    public int ProductId { get; private set; }

    /// <summary>Товар.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Порядок показа среди товаров подборки.</summary>
    public int Order { get; private set; }

    internal void SetOrder(int order) => Order = order;
}
