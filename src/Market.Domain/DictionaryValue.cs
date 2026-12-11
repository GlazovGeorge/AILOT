namespace Market.Domain;

/// <summary>
/// Одно значение словаря (например, характеристика «Цвет») — создаётся только через
/// <see cref="Dictionary.AddValue"/>, словарь владеет жизненным циклом своих значений.
/// </summary>
public sealed class DictionaryValue
{
    private DictionaryValue()
    {
    }

    internal DictionaryValue(Dictionary dictionary, string value, int order)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Значение не может быть пустым.", nameof(value));
        }

        Dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
        Value = value;
        Order = order;
        IsActive = true;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор словаря-владельца.</summary>
    public int DictionaryId { get; private set; }

    /// <summary>Словарь, которому принадлежит значение.</summary>
    public Dictionary Dictionary { get; private set; } = null!;

    /// <summary>Текст значения (например, название характеристики «Цвет»).</summary>
    public string Value { get; private set; } = string.Empty;

    /// <summary>Порядок показа среди значений словаря.</summary>
    public int Order { get; private set; }

    /// <summary>Видно ли значение продавцу при выборе — деактивированное остаётся у уже выбравших его товаров.</summary>
    public bool IsActive { get; private set; }

    /// <exception cref="ArgumentException">Значение пустое.</exception>
    public void Rename(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Значение не может быть пустым.", nameof(value));
        }

        Value = value;
    }

    /// <summary>Делает значение доступным для выбора продавцом.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Убирает значение из списка выбора — уже выбравшие его товары не меняются.</summary>
    public void Deactivate() => IsActive = false;

    internal void SetOrder(int order) => Order = order;
}
