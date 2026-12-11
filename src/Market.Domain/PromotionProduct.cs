namespace Market.Domain;

/// <summary>
/// Один товар в акции — создаётся только через <see cref="Promotion.AddProduct"/>, акция
/// владеет жизненным циклом своих товаров.
/// </summary>
public sealed class PromotionProduct
{
    private PromotionProduct()
    {
    }

    internal PromotionProduct(Promotion promotion, Product product)
    {
        Promotion = promotion ?? throw new ArgumentNullException(nameof(promotion));
        Product = product ?? throw new ArgumentNullException(nameof(product));
        // Явно, не только через навигацию — иначе повтор-проверка Promotion.AddProduct (сравнивает
        // по ProductId) не видит только что добавленный в эту же акцию товар до SaveChanges, когда
        // EF ещё не заполнил внешний ключ по навигации сам (тот же приём, что CollectionProduct).
        ProductId = product.Id;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор акции-владельца.</summary>
    public int PromotionId { get; private set; }

    /// <summary>Акция, которой принадлежит запись.</summary>
    public Promotion Promotion { get; private set; } = null!;

    /// <summary>Идентификатор товара.</summary>
    public int ProductId { get; private set; }

    /// <summary>Товар.</summary>
    public Product Product { get; private set; } = null!;
}
