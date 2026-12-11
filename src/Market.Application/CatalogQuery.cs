namespace Market.Application;

/// <summary>Порядок выдачи списка витрины.</summary>
public enum CatalogSort
{
    /// <summary>По названию — порядок по умолчанию.</summary>
    Name,

    /// <summary>Сначала дешёвые (по цене товара без акций).</summary>
    PriceAsc,

    /// <summary>Сначала дорогие.</summary>
    PriceDesc,

    /// <summary>Сначала новые — по идентификатору: даты создания у товара нет.</summary>
    Newest,
}

/// <summary>Выбранное значение характеристики (словарь <c>characteristics</c>) в срезе витрины.</summary>
public sealed record CatalogParameterFilter(int CharacteristicId, string Value);

/// <summary>
/// Срез витрины: категория, продавец, цена, только доступные, текст, порядок. Все поля
/// необязательны — пустой запрос значит «весь каталог по названию». Цена — цена товара без
/// акций: котировка считается после выборки и на фильтр не влияет. <paramref name="Parameters"/> —
/// несколько значений одной характеристики соединяются «или», разные характеристики — «и».
/// </summary>
public sealed record CatalogQuery(
    int? CategoryId = null,
    int? SellerId = null,
    long? MinPriceKopecks = null,
    long? MaxPriceKopecks = null,
    bool OrderableOnly = false,
    string? Text = null,
    CatalogSort Sort = CatalogSort.Name,
    string? Manufacturer = null,
    IReadOnlyList<CatalogParameterFilter>? Parameters = null)
{
    /// <summary>Пустой список вместо <c>null</c> — вызывающей стороне не нужно проверять.</summary>
    public IReadOnlyList<CatalogParameterFilter> Parameters { get; init; } = Parameters ?? [];
}

/// <summary>Продавец в панели фильтров: сколько товаров текущего среза у него.</summary>
public sealed record CatalogFacetSeller(int Id, string Slug, string Name, int Count);

/// <summary>Производитель в панели фильтров и на странице «Производители»: сколько товаров у него.</summary>
public sealed record CatalogFacetManufacturer(string Name, int Count);

/// <summary>Одно значение характеристики в панели фильтров: сколько товаров среза его несут.</summary>
public sealed record CatalogFacetCharacteristicValue(string Value, int Count);

/// <summary>
/// Характеристика категории со значениями, которые встречаются у товаров среза — только те,
/// что заполнены хотя бы у одного товара (пустых характеристик в панели нет).
/// </summary>
public sealed record CatalogFacetCharacteristic(
    int CharacteristicId, string Name, IReadOnlyList<CatalogFacetCharacteristicValue> Values);

/// <summary>
/// Фасеты среза: сколько найдено с учётом всех условий; границы цены, продавцы, производители
/// и характеристики — по срезу без фильтра по продавцу, цене, производителю и характеристикам,
/// чтобы панель показывала, что ещё можно выбрать. Характеристики считаются только для среза
/// одной категории (<see cref="CatalogQuery.CategoryId"/>) — иначе набор был бы смесью чужих
/// друг другу характеристик разных категорий.
/// </summary>
public sealed record CatalogFacets(
    int TotalCount,
    long? MinPriceKopecks,
    long? MaxPriceKopecks,
    IReadOnlyList<CatalogFacetSeller> Sellers,
    IReadOnlyList<CatalogFacetManufacturer> Manufacturers,
    IReadOnlyList<CatalogFacetCharacteristic> Characteristics);
