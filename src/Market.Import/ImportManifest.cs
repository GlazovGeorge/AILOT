using System.Text.Json;

namespace Market.Import;

/// <summary>
/// Манифест ограниченного прогона: какие товары источника брать, как называть продавцов, к каким
/// учётным записям их привязывать, куда класть товары без категории. Файл лежит вне репозитория
/// (путь — <c>Import:ManifestPath</c>); без него импорт идёт по всему sitemap, как и раньше.
/// </summary>
internal sealed class ImportManifest
{
    /// <summary>Манифест «ничего не ограничивать» — поведение без файла.</summary>
    public static ImportManifest Empty { get; } = new();

    /// <summary>Перекрашивать ли синие оттенки фотографий в зелёные.</summary>
    public bool RecolorBlueToGreen { get; set; }

    /// <summary>Правила для продавцов по slug магазина источника.</summary>
    public Dictionary<string, ManifestSeller> Sellers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Названия категорий по slug — для категорий, которых нет в карточках источника.</summary>
    public Dictionary<string, string> Categories { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Товары прогона. Пустой список — прогон не ограничен.</summary>
    public List<ManifestProduct> Products { get; set; } = [];

    /// <summary>Прогон ограничен списком товаров: sitemap не читается, отсутствующие не деактивируются.</summary>
    public bool IsRestricted => Products.Count > 0;

    /// <summary>Читает манифест из файла; пустой путь — <see cref="Empty"/>.</summary>
    /// <exception cref="InvalidOperationException">Файл не найден или не разобран.</exception>
    public static ImportManifest Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return Empty;
        }

        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Манифест импорта не найден: {path}");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
        var manifest = JsonSerializer.Deserialize<ImportManifest>(File.ReadAllText(path), options)
            ?? throw new InvalidOperationException($"Манифест импорта пуст: {path}");

        var duplicates = manifest.Products.GroupBy(p => p.Slug).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException("Манифест повторяет товары: " + string.Join(", ", duplicates));
        }

        return manifest;
    }

    /// <summary>Правило манифеста для товара по slug источника; <c>null</c> — товара в манифесте нет.</summary>
    public ManifestProduct? FindProduct(string slug) =>
        Products.FirstOrDefault(p => string.Equals(p.Slug, slug, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Продавец манифеста: имя и описание вместо данных источника, учётная запись кабинета.</summary>
internal sealed class ManifestSeller
{
    public string? Name { get; set; }
    public string? Description { get; set; }

    /// <summary>Email учётной записи Identity, к которой привязать продавца; пусто — без кабинета.</summary>
    public string? UserEmail { get; set; }

    /// <summary>Производитель товаров этого продавца в манифесте; пусто — не проставляется импортом.</summary>
    public string? Manufacturer { get; set; }
}

/// <summary>Товар манифеста: slug источника и, при необходимости, slug категории вместо категории карточки.</summary>
internal sealed class ManifestProduct
{
    public string Slug { get; set; } = string.Empty;
    public string? Category { get; set; }
}
