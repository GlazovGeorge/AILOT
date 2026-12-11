using System.Globalization;
using Market.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Market.Web.Catalog;

/// <summary>
/// Параметры адреса панели фильтров — одни и те же у каталога, категории, поиска и страницы
/// продавца. Мусорное значение — как отсутствие фильтра, не ошибка: адрес мог набрать кто угодно.
/// </summary>
public sealed class CatalogFilterInput
{
    /// <summary>Slug продавца; пусто — все продавцы.</summary>
    [FromQuery(Name = "seller")]
    public string? Seller { get; set; }

    /// <summary>Цена от, рубли.</summary>
    [FromQuery(Name = "min")]
    public string? Min { get; set; }

    /// <summary>Цена до, рубли.</summary>
    [FromQuery(Name = "max")]
    public string? Max { get; set; }

    /// <summary>«1» — только товары, которые можно положить в корзину.</summary>
    [FromQuery(Name = "avail")]
    public string? Avail { get; set; }

    /// <summary>`price_asc`, `price_desc`, `new`; иное — по названию.</summary>
    [FromQuery(Name = "sort")]
    public string? Sort { get; set; }

    /// <summary>Производитель — точное значение из панели фильтров; пусто — все производители.</summary>
    [FromQuery(Name = "manufacturer")]
    public string? Manufacturer { get; set; }

    /// <summary>
    /// Выбранные значения характеристик — адрес вида <c>p[id]=значение</c>, ключи с таким
    /// именем не подходят обычному связыванию по имени свойства, поэтому строкового биндинга
    /// нет: страница заполняет свойство сама через <see cref="ParseParameters"/>.
    /// </summary>
    [BindNever]
    public IReadOnlyList<CatalogParameterFilter> Parameters { get; set; } = [];

    public bool OrderableOnly => Avail == "1";

    public long? MinKopecks => ParseRubles(Min);

    public long? MaxKopecks => ParseRubles(Max);

    public CatalogSort SortOrder => Sort switch
    {
        "price_asc" => CatalogSort.PriceAsc,
        "price_desc" => CatalogSort.PriceDesc,
        "new" => CatalogSort.Newest,
        _ => CatalogSort.Name,
    };

    /// <summary>Хоть один фильтр или порядок задан — страница не каноническая (docs/SEO.md).</summary>
    public bool IsFiltered =>
        !string.IsNullOrWhiteSpace(Seller) || MinKopecks is not null || MaxKopecks is not null
        || OrderableOnly || SortOrder != CatalogSort.Name || !string.IsNullOrWhiteSpace(Manufacturer)
        || Parameters.Count > 0;

    /// <summary>Срез для запроса: категория/продавец/текст приходят от страницы, остальное — из адреса.</summary>
    public CatalogQuery ToQuery(int? categoryId, int? sellerId, string? text) =>
        new(categoryId, sellerId, MinKopecks, MaxKopecks, OrderableOnly, text, SortOrder,
            string.IsNullOrWhiteSpace(Manufacturer) ? null : Manufacturer.Trim(), Parameters);

    /// <summary>
    /// Разбирает выбранные характеристики из строки адреса — ключи <c>p[id]</c>, id — целое,
    /// значение непустое; одна характеристика может повторяться (несколько значений через «или»,
    /// см. <see cref="CatalogQuery.Parameters"/>). Мусорные ключи и значения пропускаются молча —
    /// адрес мог набрать кто угодно.
    /// </summary>
    public static IReadOnlyList<CatalogParameterFilter> ParseParameters(IQueryCollection query)
    {
        List<CatalogParameterFilter>? filters = null;
        foreach (var (key, values) in query)
        {
            if (key.Length < 4 || !key.StartsWith("p[", StringComparison.Ordinal) || key[^1] != ']')
            {
                continue;
            }

            if (!int.TryParse(key.AsSpan(2, key.Length - 3), NumberStyles.None, CultureInfo.InvariantCulture, out var characteristicId))
            {
                continue;
            }

            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                filters ??= [];
                filters.Add(new CatalogParameterFilter(characteristicId, value));
            }
        }

        return filters ?? [];
    }

    /// <summary>
    /// Ключ кэша для выбранных характеристик — <c>SetVaryByQuery</c> не берёт ключи с
    /// динамическим именем (<c>p[id]</c>), поэтому у политики «Category» отдельный
    /// <c>VaryByValue</c> на этой строке (Program.cs). Пустой запрос — прежний ключ, старый
    /// кэш без характеристик не сбрасывается добавлением этой карточки.
    /// </summary>
    public static string CacheKey(IQueryCollection query) =>
        string.Join(';', ParseParameters(query)
            .OrderBy(f => f.CharacteristicId)
            .ThenBy(f => f.Value, StringComparer.Ordinal)
            .Select(f => $"{f.CharacteristicId}:{f.Value}"));

    /// <summary>
    /// Адрес страницы с теми же фильтрами и заданным номером страницы — для пагинации и кнопки
    /// «Применить». Только непустые параметры, чтобы адреса не пухли.
    /// </summary>
    public string BuildUrl(string basePath, int page, string? text = null)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(text))
        {
            parts.Add("q=" + Uri.EscapeDataString(text));
        }

        if (!string.IsNullOrWhiteSpace(Seller))
        {
            parts.Add("seller=" + Uri.EscapeDataString(Seller));
        }

        if (MinKopecks is not null)
        {
            parts.Add("min=" + Uri.EscapeDataString(Min!.Trim()));
        }

        if (MaxKopecks is not null)
        {
            parts.Add("max=" + Uri.EscapeDataString(Max!.Trim()));
        }

        if (OrderableOnly)
        {
            parts.Add("avail=1");
        }

        if (!string.IsNullOrWhiteSpace(Manufacturer))
        {
            parts.Add("manufacturer=" + Uri.EscapeDataString(Manufacturer.Trim()));
        }

        foreach (var parameter in Parameters)
        {
            parts.Add($"p[{parameter.CharacteristicId}]=" + Uri.EscapeDataString(parameter.Value));
        }

        if (SortOrder != CatalogSort.Name)
        {
            parts.Add("sort=" + Sort);
        }

        if (page > 1)
        {
            parts.Add("pageNumber=" + page.ToString(CultureInfo.InvariantCulture));
        }

        return parts.Count == 0 ? basePath : basePath + "?" + string.Join("&", parts);
    }

    private static long? ParseRubles(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim().Replace(',', '.').Replace(" ", string.Empty);
        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var rubles)
            || rubles < 0 || rubles > 1_000_000_000m)
        {
            return null;
        }

        return (long)Math.Round(rubles * 100, MidpointRounding.AwayFromZero);
    }
}
