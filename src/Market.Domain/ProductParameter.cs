namespace Market.Domain;

/// <summary>
/// Параметр товара — характеристика (значение словаря <c>characteristics</c>, ведёт владелец)
/// и её свободное текстовое значение у конкретного товара, задаёт продавец. Создаётся только
/// через <see cref="Product.AddParameter"/> — товар владеет жизненным циклом своих параметров.
/// </summary>
public sealed class ProductParameter
{
    private ProductParameter()
    {
    }

    internal ProductParameter(Product product, DictionaryValue characteristic, string value, int order)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Значение параметра не может быть пустым.", nameof(value));
        }

        if (value.Length > 200)
        {
            throw new ArgumentException("Значение параметра не может быть длиннее 200 знаков.", nameof(value));
        }

        Product = product ?? throw new ArgumentNullException(nameof(product));
        Characteristic = characteristic ?? throw new ArgumentNullException(nameof(characteristic));
        // Явно, не только через навигацию — иначе повтор-проверка Product.AddParameter (сравнивает
        // по CharacteristicId) не видит только что добавленный этому же товару параметр до
        // SaveChanges, когда EF ещё не заполнил внешний ключ по навигации сам.
        CharacteristicId = characteristic.Id;
        Value = value;
        Order = order;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор товара-владельца.</summary>
    public int ProductId { get; private set; }

    /// <summary>Товар, которому принадлежит параметр.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Идентификатор характеристики (значения словаря <c>characteristics</c>).</summary>
    public int CharacteristicId { get; private set; }

    /// <summary>Характеристика — название параметра, ведёт владелец площадки.</summary>
    public DictionaryValue Characteristic { get; private set; } = null!;

    /// <summary>Значение параметра — свободный текст, задаёт продавец.</summary>
    public string Value { get; private set; } = string.Empty;

    /// <summary>Порядок показа среди параметров товара.</summary>
    public int Order { get; private set; }

    /// <exception cref="ArgumentException">Значение пустое или длиннее 200 знаков.</exception>
    internal void UpdateValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Значение параметра не может быть пустым.", nameof(value));
        }

        if (value.Length > 200)
        {
            throw new ArgumentException("Значение параметра не может быть длиннее 200 знаков.", nameof(value));
        }

        Value = value;
    }

    internal void SetOrder(int order) => Order = order;
}
