namespace Market.Domain;

/// <summary>
/// Словарь значений, которым распоряжается владелец площадки (характеристики товаров и т.п.) —
/// продавец выбирает из активных значений, не вводит текст сам. Пока заведён только словарь
/// <c>characteristics</c>; схема рассчитана на другие словари позже, без миграции формы.
/// </summary>
public sealed class Dictionary
{
    private readonly List<DictionaryValue> _values = [];

    private Dictionary()
    {
    }

    /// <exception cref="ArgumentException">Ключ или название пустые.</exception>
    public Dictionary(string key, string name)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Ключ словаря не может быть пустым.", nameof(key));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название словаря не может быть пустым.", nameof(name));
        }

        Key = key;
        Name = name;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Программный ключ словаря — не меняется, на него ссылается код.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>Название для консоли.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Значения словаря.</summary>
    public IReadOnlyCollection<DictionaryValue> Values => _values;

    /// <summary>Добавляет значение в конец списка (следующий порядковый номер).</summary>
    /// <exception cref="ArgumentException">Значение пустое.</exception>
    public DictionaryValue AddValue(string value)
    {
        var order = _values.Count == 0 ? 0 : _values.Max(v => v.Order) + 1;
        var dictionaryValue = new DictionaryValue(this, value, order);
        _values.Add(dictionaryValue);
        return dictionaryValue;
    }

    /// <summary>Меняет местами порядок с предыдущим по порядку значением.</summary>
    /// <exception cref="InvalidOperationException">Значение не принадлежит словарю, либо уже первое.</exception>
    public void MoveValueUp(DictionaryValue value) => SwapOrder(value, -1);

    /// <summary>Меняет местами порядок со следующим по порядку значением.</summary>
    /// <exception cref="InvalidOperationException">Значение не принадлежит словарю, либо уже последнее.</exception>
    public void MoveValueDown(DictionaryValue value) => SwapOrder(value, 1);

    private void SwapOrder(DictionaryValue value, int direction)
    {
        ArgumentNullException.ThrowIfNull(value);
        var ordered = _values.OrderBy(v => v.Order).ToList();
        var index = ordered.IndexOf(value);
        if (index < 0)
        {
            throw new InvalidOperationException("Значение не найдено.");
        }

        var swapWith = index + direction;
        if (swapWith < 0 || swapWith >= ordered.Count)
        {
            throw new InvalidOperationException("Значение уже на краю списка.");
        }

        var currentOrder = ordered[index].Order;
        ordered[index].SetOrder(ordered[swapWith].Order);
        ordered[swapWith].SetOrder(currentOrder);
    }
}
