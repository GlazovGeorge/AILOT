namespace Ailot.Domain;

/// <summary>
/// Товар каталога. Принадлежит ровно одному продавцу; варианты и фотографии — его собственные
/// (агрегат): добавляются только через <see cref="AddVariant"/> и <see cref="AddImage"/>.
/// </summary>
public sealed class Product
{
    private readonly List<ProductVariant> _variants = [];
    private readonly List<ProductImage> _images = [];
    private readonly List<ProductParameter> _parameters = [];
    private readonly List<ProductDocument> _documents = [];
    private readonly List<SolutionProblem> _solvedProblems = [];

    private Product()
    {
    }

    /// <summary>Создаёт товар. Новый товар активен сразу.</summary>
    /// <exception cref="ArgumentException">Название пустое, цена или остаток отрицательны.</exception>
    public Product(
        Slug slug,
        Seller seller,
        Category category,
        string name,
        string sku,
        string shortDescription,
        string descriptionHtml,
        long priceKopecks,
        int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название товара не может быть пустым.", nameof(name));
        }

        if (priceKopecks < 0)
        {
            throw new ArgumentException("Цена не может быть отрицательной.", nameof(priceKopecks));
        }

        if (stockQuantity < 0)
        {
            throw new ArgumentException("Остаток не может быть отрицательным.", nameof(stockQuantity));
        }

        Slug = slug ?? throw new ArgumentNullException(nameof(slug));
        Seller = seller ?? throw new ArgumentNullException(nameof(seller));
        Category = category ?? throw new ArgumentNullException(nameof(category));
        Name = name;
        Sku = sku;
        ShortDescription = shortDescription;
        DescriptionHtml = descriptionHtml;
        PriceKopecks = priceKopecks;
        StockQuantity = stockQuantity;
        IsActive = true;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>URL-адрес страницы товара.</summary>
    public Slug Slug { get; private set; } = null!;

    /// <summary>Идентификатор продавца-владельца.</summary>
    public int SellerId { get; private set; }

    /// <summary>Продавец, которому принадлежит товар.</summary>
    public Seller Seller { get; private set; } = null!;

    /// <summary>Идентификатор категории.</summary>
    public int CategoryId { get; private set; }

    /// <summary>Категория товара.</summary>
    public Category Category { get; private set; } = null!;

    /// <summary>Название товара.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Артикул.</summary>
    public string Sku { get; private set; } = string.Empty;

    /// <summary>Краткое описание для карточки в списке.</summary>
    public string ShortDescription { get; private set; } = string.Empty;

    /// <summary>Полное описание в виде очищенного HTML.</summary>
    public string DescriptionHtml { get; private set; } = string.Empty;

    /// <summary>Цена в копейках.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Остаток на складе.</summary>
    public int StockQuantity { get; private set; }

    /// <summary>Показывается ли товар на витрине.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Момент сертификации решения платформой; <c>null</c> — не сертифицировано.</summary>
    public DateTime? CertifiedAtUtc { get; private set; }

    /// <summary>Отмечает решение сертифицированным: бейдж «проверено AILOT» в каталоге.</summary>
    public void Certify(DateTime certifiedAtUtc)
    {
        CertifiedAtUtc = certifiedAtUtc;
    }

    /// <summary>Со склада или под заказ: под заказ остаток на доступность не влияет.</summary>
    public AvailabilityMode Availability { get; private set; } = AvailabilityMode.InStock;

    /// <summary>Срок изготовления или поставки в днях; <c>null</c> — не назван продавцом.</summary>
    public int? LeadTimeDays { get; private set; }

    /// <summary>Можно ли положить товар (без варианта) в корзину: под заказ — всегда, со склада — по остатку.</summary>
    public bool IsOrderable => Availability == AvailabilityMode.MadeToOrder || StockQuantity > 0;

    /// <summary>Можно ли положить вариант в корзину: вариант наследует режим товара, остаток — свой.</summary>
    public bool IsVariantOrderable(ProductVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        return Availability == AvailabilityMode.MadeToOrder || variant.StockQuantity > 0;
    }

    /// <summary>
    /// Скрыт ли товар решением владельца площадки (модерация консоли) — отдельно от
    /// <see cref="IsActive"/>, которым распоряжается сам продавец.
    /// </summary>
    public bool HiddenByOwner { get; private set; }

    /// <summary>
    /// Причина скрытия, назначенная владельцем площадки — видна продавцу в кабинете.
    /// Пусто, пока товар не скрыт.
    /// </summary>
    public string HiddenReason { get; private set; } = string.Empty;

    /// <summary>Ручные SEO-поля карточки; пустые — действуют формулы витрины.</summary>
    public SeoFields Seo { get; private set; } = SeoFields.Empty;

    /// <summary>Производитель — свободный текст продавца, отдельно от самого продавца площадки. Пусто — не указан.</summary>
    public string Manufacturer { get; private set; } = string.Empty;

    /// <summary>
    /// Отметка «Проверено площадкой» — ставит владелец в консоли на конкретный товар, не связана
    /// с модерацией продавца (<see cref="HiddenByOwner"/>) и не заменяет её.
    /// </summary>
    public bool VerifiedByOwner { get; private set; }

    /// <summary>Варианты товара.</summary>
    public IReadOnlyCollection<ProductVariant> Variants => _variants;

    /// <summary>Фотографии товара.</summary>
    public IReadOnlyCollection<ProductImage> Images => _images;

    /// <summary>Параметры (характеристики) товара.</summary>
    public IReadOnlyCollection<ProductParameter> Parameters => _parameters;

    /// <summary>Документы товара (инструкция, паспорт, сертификат).</summary>
    public IReadOnlyCollection<ProductDocument> Documents => _documents;

    /// <summary>Какие проблемы словаря решает товар и с какими показателями; набор ведёт служба связей.</summary>
    public IReadOnlyCollection<SolutionProblem> SolvedProblems => _solvedProblems;

    /// <summary>Добавляет вариант товара.</summary>
    public ProductVariant AddVariant(string code, string name, long priceKopecks, int stockQuantity)
    {
        var variant = new ProductVariant(this, code, name, priceKopecks, stockQuantity);
        _variants.Add(variant);
        return variant;
    }

    /// <summary>
    /// Убирает вариант из товара. Принимает сам вариант, не идентификатор, — тем же приёмом,
    /// что <see cref="RemoveImage"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Вариант не принадлежит этому товару.</exception>
    public void RemoveVariant(ProductVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        if (!_variants.Remove(variant))
        {
            throw new InvalidOperationException("Вариант не найден.");
        }
    }

    /// <summary>Добавляет фотографию товара.</summary>
    public ProductImage AddImage(int displayOrder, string filePath, int width, int height)
    {
        var image = new ProductImage(this, displayOrder, filePath, width, height);
        _images.Add(image);
        return image;
    }

    /// <summary>
    /// Убирает фотографию из товара. Файлы на диске — забота вызывающей стороны. Принимает саму
    /// фотографию, не идентификатор, — до сохранения в БД (в тестах, при пакетной загрузке) у новых
    /// фотографий ещё нет назначенного EF Core <c>Id</c>, различить их можно только по ссылке.
    /// </summary>
    /// <exception cref="InvalidOperationException">Фотография не принадлежит этому товару.</exception>
    public void RemoveImage(ProductImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!_images.Remove(image))
        {
            throw new InvalidOperationException("Фотография не найдена.");
        }
    }

    /// <summary>Меняет местами порядок показа с предыдущей по порядку фотографией.</summary>
    /// <exception cref="InvalidOperationException">Фотография не принадлежит товару, либо она уже первая.</exception>
    public void MoveImageUp(ProductImage image) => SwapDisplayOrder(image, -1);

    /// <summary>Меняет местами порядок показа со следующей по порядку фотографией.</summary>
    /// <exception cref="InvalidOperationException">Фотография не принадлежит товару, либо она уже последняя.</exception>
    public void MoveImageDown(ProductImage image) => SwapDisplayOrder(image, 1);

    private void SwapDisplayOrder(ProductImage image, int direction)
    {
        ArgumentNullException.ThrowIfNull(image);
        var ordered = _images.OrderBy(i => i.DisplayOrder).ToList();
        var index = ordered.IndexOf(image);
        if (index < 0)
        {
            throw new InvalidOperationException("Фотография не найдена.");
        }

        var swapWith = index + direction;
        if (swapWith < 0 || swapWith >= ordered.Count)
        {
            throw new InvalidOperationException("Фотография уже на краю списка.");
        }

        var currentOrder = ordered[index].DisplayOrder;
        ordered[index].SetDisplayOrder(ordered[swapWith].DisplayOrder);
        ordered[swapWith].SetDisplayOrder(currentOrder);
    }

    /// <summary>
    /// Обновляет карточку товара (название, категорию, цену, остаток, описания). Продавца
    /// и slug не меняет — переезд товара к другому продавцу или смена адреса не входит в задачу
    /// обычного обновления карточки.
    /// </summary>
    /// <exception cref="ArgumentException">Название пустое, цена или остаток отрицательны.</exception>
    public void UpdateDetails(
        Category category,
        string name,
        string sku,
        string shortDescription,
        string descriptionHtml,
        long priceKopecks,
        int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название товара не может быть пустым.", nameof(name));
        }

        if (priceKopecks < 0)
        {
            throw new ArgumentException("Цена не может быть отрицательной.", nameof(priceKopecks));
        }

        if (stockQuantity < 0)
        {
            throw new ArgumentException("Остаток не может быть отрицательным.", nameof(stockQuantity));
        }

        Category = category ?? throw new ArgumentNullException(nameof(category));
        Name = name;
        Sku = sku;
        ShortDescription = shortDescription;
        DescriptionHtml = descriptionHtml;
        PriceKopecks = priceKopecks;
        StockQuantity = stockQuantity;
    }

    /// <summary>
    /// Меняет адрес товара. Отдельно от <see cref="UpdateDetails"/> — смена адреса ломает
    /// существующие ссылки на товар, вызывающая сторона должна предупредить об этом.
    /// </summary>
    public void ChangeSlug(Slug slug) => Slug = slug ?? throw new ArgumentNullException(nameof(slug));

    /// <summary>Заменяет SEO-поля целиком.</summary>
    public void SetSeo(SeoFields seo) => Seo = seo ?? throw new ArgumentNullException(nameof(seo));

    /// <summary>
    /// Цена к показу на момент <paramref name="nowUtc"/> — единственное место, где скидка
    /// применяется к цене товара (скидки не суммируются, действует наибольшая — акция или
    /// промокод, что больше). <paramref name="promotions"/> — уже отобранные акции этого товара
    /// (вызывающая сторона решает, какие акции сюда относятся; домен товара про хранилище акций
    /// не знает); <paramref name="promoCode"/> — введённый покупателем код, действует только на
    /// товары своего продавца.
    /// </summary>
    public PriceQuote PriceAt(DateTime nowUtc, IReadOnlyCollection<Promotion> promotions, PromoCode? promoCode = null)
    {
        var discount = promotions
            .Where(p => p.IsActiveAt(nowUtc))
            .Select(p => p.CalculateDiscount(PriceKopecks))
            .DefaultIfEmpty(0L)
            .Max();
        if (promoCode is not null && promoCode.SellerId == SellerId && promoCode.IsApplicableAt(nowUtc))
        {
            discount = Math.Max(discount, promoCode.CalculateDiscount(PriceKopecks));
        }

        return new PriceQuote(PriceKopecks, discount);
    }

    /// <summary>Наибольший срок, который продавец может назвать, — год: дальше это не срок, а отсутствие обещания.</summary>
    public const int MaxLeadTimeDays = 365;

    /// <summary>
    /// Задаёт режим наличия и срок. Срок необязателен в обоих режимах: со склада он означает
    /// «отгрузка через N дней», под заказ — «изготовление N дней».
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Срок вне диапазона 1–365 дней.</exception>
    public void SetAvailability(AvailabilityMode availability, int? leadTimeDays)
    {
        if (leadTimeDays is < 1 or > MaxLeadTimeDays)
        {
            throw new ArgumentOutOfRangeException(nameof(leadTimeDays), $"Срок — от 1 до {MaxLeadTimeDays} дней.");
        }

        Availability = availability;
        LeadTimeDays = leadTimeDays;
    }

    /// <summary>Показывает товар на витрине.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Скрывает товар с витрины, не удаляя его (источник больше его не отдаёт).</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Скрывает товар решением владельца площадки — продавец не может отменить сам. Причина
    /// обязательна: продавец должен видеть, почему его товар пропал с витрины.
    /// </summary>
    /// <exception cref="ArgumentException">Причина пустая.</exception>
    public void HideByOwner(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Причина скрытия не может быть пустой.", nameof(reason));
        }

        HiddenByOwner = true;
        HiddenReason = reason;
    }

    /// <summary>Снимает скрытие, наложенное владельцем площадки.</summary>
    public void UnhideByOwner()
    {
        HiddenByOwner = false;
        HiddenReason = string.Empty;
    }

    /// <summary>Наибольшая длина производителя — как у названия колонки, а не выдуманное число.</summary>
    public const int MaxManufacturerLength = 120;

    /// <summary>Задаёт производителя — свободный текст продавца; пустая строка означает «не указан».</summary>
    /// <exception cref="ArgumentException">Длиннее <see cref="MaxManufacturerLength"/> знаков.</exception>
    public void SetManufacturer(string manufacturer)
    {
        var trimmed = (manufacturer ?? string.Empty).Trim();
        if (trimmed.Length > MaxManufacturerLength)
        {
            throw new ArgumentException($"Производитель — не длиннее {MaxManufacturerLength} знаков.", nameof(manufacturer));
        }

        Manufacturer = trimmed;
    }

    /// <summary>Largest industry value length — the column width.</summary>
    public const int MaxIndustryLength = 120;

    /// <summary>Largest stack value length — the column width.</summary>
    public const int MaxStackLength = 300;

    /// <summary>Largest maturity value length — the column width.</summary>
    public const int MaxMaturityLength = 60;

    /// <summary>Largest limitations value length — the column width.</summary>
    public const int MaxLimitationsLength = 500;

    /// <summary>Industry of the solution for the registry filters; empty when not filled.</summary>
    public string Industry { get; private set; } = string.Empty;

    /// <summary>Technology stack of the solution; empty when not filled.</summary>
    public string Stack { get; private set; } = string.Empty;

    /// <summary>Maturity of the solution: pilot, product, rollout; empty when not filled.</summary>
    public string Maturity { get; private set; } = string.Empty;

    /// <summary>Known limitations of the solution; empty when not filled.</summary>
    public string Limitations { get; private set; } = string.Empty;

    /// <summary>Fills the registry attributes of the solution card.</summary>
    /// <exception cref="ArgumentException">A value is longer than its column.</exception>
    public void SetRegistryAttributes(string industry, string stack, string maturity, string limitations)
    {
        Industry = TrimTo(industry, MaxIndustryLength, nameof(industry));
        Stack = TrimTo(stack, MaxStackLength, nameof(stack));
        Maturity = TrimTo(maturity, MaxMaturityLength, nameof(maturity));
        Limitations = TrimTo(limitations, MaxLimitationsLength, nameof(limitations));
    }

    private static string TrimTo(string? value, int maxLength, string parameterName)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value cannot be longer than {maxLength} characters.", parameterName);
        }

        return trimmed;
    }

    /// <summary>Ставит отметку «Проверено площадкой».</summary>
    public void VerifyByOwner() => VerifiedByOwner = true;

    /// <summary>Снимает отметку «Проверено площадкой».</summary>
    public void UnverifyByOwner() => VerifiedByOwner = false;

    /// <summary>Добавляет параметр товара — характеристику и её значение. Повтор той же характеристики отклонён.</summary>
    /// <exception cref="ArgumentException">Значение пустое или длиннее 200 знаков.</exception>
    /// <exception cref="InvalidOperationException">У товара уже есть параметр с этой характеристикой.</exception>
    public ProductParameter AddParameter(DictionaryValue characteristic, string value)
    {
        ArgumentNullException.ThrowIfNull(characteristic);
        if (_parameters.Any(p => p.CharacteristicId == characteristic.Id))
        {
            throw new InvalidOperationException("У товара уже есть параметр с этой характеристикой.");
        }

        var order = _parameters.Count == 0 ? 0 : _parameters.Max(p => p.Order) + 1;
        var parameter = new ProductParameter(this, characteristic, value, order);
        _parameters.Add(parameter);
        return parameter;
    }

    /// <summary>Правит значение параметра — характеристику не меняет, у домена нет метода её смены.</summary>
    /// <exception cref="ArgumentException">Значение пустое или длиннее 200 знаков.</exception>
    public void UpdateParameterValue(ProductParameter parameter, string value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        if (!_parameters.Contains(parameter))
        {
            throw new InvalidOperationException("Параметр не найден.");
        }

        parameter.UpdateValue(value);
    }

    /// <summary>
    /// Убирает параметр из товара. Принимает сам параметр, не идентификатор, — тем же приёмом,
    /// что <see cref="RemoveImage"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Параметр не принадлежит этому товару.</exception>
    public void RemoveParameter(ProductParameter parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        if (!_parameters.Remove(parameter))
        {
            throw new InvalidOperationException("Параметр не найден.");
        }
    }

    /// <summary>Меняет местами порядок показа с предыдущим по порядку параметром.</summary>
    /// <exception cref="InvalidOperationException">Параметр не принадлежит товару, либо он уже первый.</exception>
    public void MoveParameterUp(ProductParameter parameter) => SwapParameterOrder(parameter, -1);

    /// <summary>Меняет местами порядок показа со следующим по порядку параметром.</summary>
    /// <exception cref="InvalidOperationException">Параметр не принадлежит товару, либо он уже последний.</exception>
    public void MoveParameterDown(ProductParameter parameter) => SwapParameterOrder(parameter, 1);

    private void SwapParameterOrder(ProductParameter parameter, int direction)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        var ordered = _parameters.OrderBy(p => p.Order).ToList();
        var index = ordered.IndexOf(parameter);
        if (index < 0)
        {
            throw new InvalidOperationException("Параметр не найден.");
        }

        var swapWith = index + direction;
        if (swapWith < 0 || swapWith >= ordered.Count)
        {
            throw new InvalidOperationException("Параметр уже на краю списка.");
        }

        var currentOrder = ordered[index].Order;
        ordered[index].SetOrder(ordered[swapWith].Order);
        ordered[swapWith].SetOrder(currentOrder);
    }

    /// <summary>Добавляет документ товара — файл на диске кладёт вызывающая сторона.</summary>
    public ProductDocument AddDocument(string title, string filePath, long sizeBytes)
    {
        var order = _documents.Count == 0 ? 0 : _documents.Max(d => d.DisplayOrder) + 1;
        var document = new ProductDocument(this, title, filePath, sizeBytes, order);
        _documents.Add(document);
        return document;
    }

    /// <summary>
    /// Убирает документ из товара. Принимает сам документ, не идентификатор, — тем же приёмом,
    /// что <see cref="RemoveImage"/>. Файл на диске — забота вызывающей стороны.
    /// </summary>
    /// <exception cref="InvalidOperationException">Документ не принадлежит этому товару.</exception>
    public void RemoveDocument(ProductDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!_documents.Remove(document))
        {
            throw new InvalidOperationException("Документ не найден.");
        }
    }

    /// <summary>Меняет местами порядок показа с предыдущим по порядку документом.</summary>
    /// <exception cref="InvalidOperationException">Документ не принадлежит товару, либо он уже первый.</exception>
    public void MoveDocumentUp(ProductDocument document) => SwapDocumentOrder(document, -1);

    /// <summary>Меняет местами порядок показа со следующим по порядку документом.</summary>
    /// <exception cref="InvalidOperationException">Документ не принадлежит товару, либо он уже последний.</exception>
    public void MoveDocumentDown(ProductDocument document) => SwapDocumentOrder(document, 1);

    private void SwapDocumentOrder(ProductDocument document, int direction)
    {
        ArgumentNullException.ThrowIfNull(document);
        var ordered = _documents.OrderBy(d => d.DisplayOrder).ToList();
        var index = ordered.IndexOf(document);
        if (index < 0)
        {
            throw new InvalidOperationException("Документ не найден.");
        }

        var swapWith = index + direction;
        if (swapWith < 0 || swapWith >= ordered.Count)
        {
            throw new InvalidOperationException("Документ уже на краю списка.");
        }

        var currentOrder = ordered[index].DisplayOrder;
        ordered[index].SetDisplayOrder(ordered[swapWith].DisplayOrder);
        ordered[swapWith].SetDisplayOrder(currentOrder);
    }

    /// <summary>
    /// Добавляет вариант товара или обновляет существующий с тем же кодом — источник импорта
    /// не обязан помнить, видел он этот код раньше.
    /// </summary>
    public ProductVariant UpsertVariant(string code, string name, long priceKopecks, int stockQuantity)
    {
        var existing = _variants.FirstOrDefault(v => v.Code == code);
        if (existing is not null)
        {
            existing.UpdateDetails(name, priceKopecks, stockQuantity);
            return existing;
        }

        return AddVariant(code, name, priceKopecks, stockQuantity);
    }

    /// <summary>
    /// Добавляет фотографию на данной позиции или обновляет её, если позиция уже занята —
    /// повторный импорт не плодит дубли фотографий.
    /// </summary>
    public ProductImage UpsertImage(int displayOrder, string filePath, int width, int height)
    {
        var existing = _images.FirstOrDefault(i => i.DisplayOrder == displayOrder);
        if (existing is not null)
        {
            existing.UpdateDetails(filePath, width, height);
            return existing;
        }

        return AddImage(displayOrder, filePath, width, height);
    }
}
