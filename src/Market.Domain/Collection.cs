namespace Market.Domain;

/// <summary>
/// Подборка товаров на главной странице — заводит и ведёт владелец площадки. Владеет своими
/// товарами (агрегат): добавляются только через <see cref="AddProduct"/>.
/// </summary>
public sealed class Collection
{
    private readonly List<CollectionProduct> _products = [];

    private Collection()
    {
    }

    /// <exception cref="ArgumentException">Название пустое.</exception>
    public Collection(string name, int order)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название подборки не может быть пустым.", nameof(name));
        }

        Name = name;
        Order = order;
        IsVisible = true;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Название подборки.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Порядок показа среди подборок.</summary>
    public int Order { get; private set; }

    /// <summary>Включена ли подборка владельцем.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>Товары подборки.</summary>
    public IReadOnlyCollection<CollectionProduct> Products => _products;

    /// <exception cref="ArgumentException">Название пустое.</exception>
    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название подборки не может быть пустым.", nameof(name));
        }

        Name = name;
    }

    /// <summary>
    /// Задаёт порядок показа — используется консолью при перестановке с соседней подборкой
    /// (плоский список без владеющего агрегата, перестановка решается на уровне сервиса).
    /// </summary>
    public void SetOrder(int order) => Order = order;

    /// <summary>Включает подборку.</summary>
    public void Activate() => IsVisible = true;

    /// <summary>Выключает подборку.</summary>
    public void Deactivate() => IsVisible = false;

    /// <summary>Добавляет товар в конец подборки. Повтор того же товара отклоняется.</summary>
    /// <exception cref="InvalidOperationException">Товар уже есть в подборке.</exception>
    public CollectionProduct AddProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (_products.Any(p => p.ProductId == product.Id))
        {
            throw new InvalidOperationException("Этот товар уже добавлен в подборку.");
        }

        var order = _products.Count == 0 ? 0 : _products.Max(p => p.Order) + 1;
        var item = new CollectionProduct(this, product, order);
        _products.Add(item);
        return item;
    }

    /// <summary>Убирает товар из подборки. Принимает саму запись, не идентификатор товара.</summary>
    /// <exception cref="InvalidOperationException">Запись не принадлежит этой подборке.</exception>
    public void RemoveProduct(CollectionProduct product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (!_products.Remove(product))
        {
            throw new InvalidOperationException("Товар не найден в подборке.");
        }
    }

    /// <summary>Меняет местами порядок показа с предыдущим по порядку товаром.</summary>
    /// <exception cref="InvalidOperationException">Товар не принадлежит подборке, либо он уже первый.</exception>
    public void MoveProductUp(CollectionProduct product) => SwapOrder(product, -1);

    /// <summary>Меняет местами порядок показа со следующим по порядку товаром.</summary>
    /// <exception cref="InvalidOperationException">Товар не принадлежит подборке, либо он уже последний.</exception>
    public void MoveProductDown(CollectionProduct product) => SwapOrder(product, 1);

    private void SwapOrder(CollectionProduct product, int direction)
    {
        ArgumentNullException.ThrowIfNull(product);
        var ordered = _products.OrderBy(p => p.Order).ToList();
        var index = ordered.IndexOf(product);
        if (index < 0)
        {
            throw new InvalidOperationException("Товар не найден в подборке.");
        }

        var swapWith = index + direction;
        if (swapWith < 0 || swapWith >= ordered.Count)
        {
            throw new InvalidOperationException("Товар уже на краю списка.");
        }

        var currentOrder = ordered[index].Order;
        ordered[index].SetOrder(ordered[swapWith].Order);
        ordered[swapWith].SetOrder(currentOrder);
    }
}
