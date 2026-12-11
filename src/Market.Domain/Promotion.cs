namespace Market.Domain;

/// <summary>
/// Акция продавца — скидка на выбранные им товары на период. Скидки — инструмент продавца на
/// свои товары, скидок площадки нет. Владеет своими товарами (агрегат): добавляются только
/// через <see cref="AddProduct"/>.
/// </summary>
public sealed class Promotion
{
    private readonly List<PromotionProduct> _products = [];

    private Promotion()
    {
    }

    /// <exception cref="ArgumentException">
    /// Название пустое, конец периода раньше начала, значение скидки отрицательно, либо
    /// процентная скидка больше 100.
    /// </exception>
    public Promotion(int sellerId, string name, DateTime fromUtc, DateTime toUtc, DiscountType discountType, long value)
    {
        Validate(name, fromUtc, toUtc, discountType, value);

        SellerId = sellerId;
        Name = name;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        DiscountType = discountType;
        Value = value;
        IsActive = true;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Продавец-владелец акции.</summary>
    public int SellerId { get; private set; }

    /// <summary>Название акции.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Начало периода действия.</summary>
    public DateTime FromUtc { get; private set; }

    /// <summary>Конец периода действия.</summary>
    public DateTime ToUtc { get; private set; }

    /// <summary>Как задано значение скидки.</summary>
    public DiscountType DiscountType { get; private set; }

    /// <summary>Значение скидки — проценты (0–100) либо копейки, смотря по <see cref="DiscountType"/>.</summary>
    public long Value { get; private set; }

    /// <summary>Включена ли акция продавцом — независимо от периода действия.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Товары, на которые распространяется акция.</summary>
    public IReadOnlyCollection<PromotionProduct> Products => _products;

    /// <summary>
    /// Условия акции — период и размер скидки. Товары акции должны быть загружены вместе с
    /// <see cref="PromotionProduct.Product"/>: новая скидка проверяется против цены каждого.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Название пустое, конец периода раньше начала, значение скидки отрицательно, процентная
    /// скидка больше 100, либо новая скидка не меньше цены одного из товаров акции.
    /// </exception>
    public void UpdateDetails(string name, DateTime fromUtc, DateTime toUtc, DiscountType discountType, long value)
    {
        Validate(name, fromUtc, toUtc, discountType, value);
        var free = _products.FirstOrDefault(p => MakesFree(discountType, value, p.Product.PriceKopecks));
        if (free is not null)
        {
            throw new ArgumentException(
                $"Скидка не меньше цены товара «{free.Product.Name}» — товар стал бы бесплатным.", nameof(value));
        }

        Name = name;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        DiscountType = discountType;
        Value = value;
    }

    /// <summary>Включает акцию.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Выключает акцию — до конца периода или насовсем.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Действует ли акция прямо сейчас — включённость и период разом.</summary>
    public bool IsActiveAt(DateTime nowUtc) => IsActive && FromUtc <= nowUtc && nowUtc <= ToUtc;

    /// <summary>
    /// Размер скидки для цены без скидки. Зажим сверху — страховка: скидка, не меньшая цены,
    /// в акцию не попадает (<see cref="AddProduct"/>, <see cref="UpdateDetails"/>), но цена
    /// товара может измениться уже после добавления.
    /// </summary>
    public long CalculateDiscount(long listPriceKopecks) =>
        Math.Clamp(Discount(DiscountType, Value, listPriceKopecks), 0, listPriceKopecks);

    /// <summary>
    /// Добавляет товар в акцию. Повтор того же товара отклоняется; отклоняется и товар, который
    /// скидка сделала бы бесплатным — бесплатный товар через акцию недостижим (решение владельца).
    /// </summary>
    /// <exception cref="InvalidOperationException">Товар уже есть в акции, либо скидка не меньше его цены.</exception>
    public PromotionProduct AddProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (_products.Any(p => p.ProductId == product.Id))
        {
            throw new InvalidOperationException("Этот товар уже добавлен в акцию.");
        }

        if (MakesFree(DiscountType, Value, product.PriceKopecks))
        {
            throw new InvalidOperationException("Скидка не меньше цены товара — товар стал бы бесплатным.");
        }

        var item = new PromotionProduct(this, product);
        _products.Add(item);
        return item;
    }

    /// <summary>Убирает товар из акции. Принимает саму запись, не идентификатор товара.</summary>
    /// <exception cref="InvalidOperationException">Запись не принадлежит этой акции.</exception>
    public void RemoveProduct(PromotionProduct product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (!_products.Remove(product))
        {
            throw new InvalidOperationException("Товар не найден в акции.");
        }
    }

    private static long Discount(DiscountType discountType, long value, long listPriceKopecks) =>
        discountType == DiscountType.Percent ? listPriceKopecks * value / 100 : value;

    private static bool MakesFree(DiscountType discountType, long value, long listPriceKopecks) =>
        Discount(discountType, value, listPriceKopecks) >= listPriceKopecks;

    private static void Validate(string name, DateTime fromUtc, DateTime toUtc, DiscountType discountType, long value)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название акции не может быть пустым.", nameof(name));
        }

        if (fromUtc > toUtc)
        {
            throw new ArgumentException("Начало периода не может быть позже конца.", nameof(fromUtc));
        }

        if (value < 0)
        {
            throw new ArgumentException("Скидка не может быть отрицательной.", nameof(value));
        }

        if (discountType == DiscountType.Percent && value > 100)
        {
            throw new ArgumentException("Процентная скидка не может быть больше 100.", nameof(value));
        }
    }
}
