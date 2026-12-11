using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Market.Import;

/// <summary>
/// Доступ к источнику каталога: sitemap, карточки товаров, оригиналы фотографий. Каждый ответ
/// кэшируется на диске вне репозитория — повторный прогон не обстреливает источник заново
/// (источник рано или поздно перестанет отвечать). Сетевые запросы — с тремя попытками и вежливой паузой;
/// кэш-хиты паузы не ждут.
/// </summary>
internal sealed class SourceClient(HttpClient httpClient, ImportOptions options)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Читает sitemap источника и возвращает slug'и всех товаров.</summary>
    public async Task<IReadOnlyList<string>> FetchProductSlugsAsync(CancellationToken ct)
    {
        var cacheFile = Path.Combine(options.CacheDirectory, "sitemap.xml");
        var xml = await GetCachedTextAsync(cacheFile, $"{options.SourceBaseUrl}/__sitemap__/products.xml", ct)
            ?? throw new InvalidOperationException("Не удалось получить sitemap источника.");

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        return XDocument.Parse(xml).Root!.Elements(ns + "url")
            .Select(u => (string?)u.Element(ns + "loc"))
            .Where(loc => !string.IsNullOrWhiteSpace(loc))
            .Select(loc => loc!.TrimEnd('/').Split('/')[^1])
            .ToList();
    }

    /// <summary>
    /// Возвращает карточку товара, либо <c>null</c>, если её не удалось получить или разобрать —
    /// вызывающий код отражает это в отчёте прогона, не молчанием.
    /// </summary>
    public async Task<SourceProduct?> FetchProductAsync(string slug, CancellationToken ct)
    {
        var cacheFile = Path.Combine(options.CacheDirectory, "products", slug + ".json");
        var json = await GetCachedTextAsync(cacheFile, $"{options.SourceBaseUrl}/api-front/v1/products/{slug}", ct);
        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SourceProduct>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Скачивает оригинал фотографии по относительному пути источника (с кэшем).</summary>
    public async Task<byte[]?> DownloadImageAsync(string sourcePath, CancellationToken ct)
    {
        var url = sourcePath.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? sourcePath
            : options.SourceBaseUrl + sourcePath;

        var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(url)));
        var cacheFile = Path.Combine(options.CacheDirectory, "images", hash + ".orig");
        return await GetCachedBytesAsync(cacheFile, url, ct);
    }

    private async Task<string?> GetCachedTextAsync(string cacheFile, string url, CancellationToken ct)
    {
        var bytes = await GetCachedBytesAsync(cacheFile, url, ct);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    private async Task<byte[]?> GetCachedBytesAsync(string cacheFile, string url, CancellationToken ct)
    {
        if (File.Exists(cacheFile))
        {
            return await File.ReadAllBytesAsync(cacheFile, ct);
        }

        var bytes = await DownloadWithRetryAsync(url, ct);
        if (bytes is null)
        {
            return null;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(cacheFile)!);
        await File.WriteAllBytesAsync(cacheFile, bytes, ct);
        return bytes;
    }

    private async Task<byte[]?> DownloadWithRetryAsync(string url, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var response = await httpClient.GetAsync(url, ct);
                if (response.IsSuccessStatusCode)
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync(ct);
                    await Task.Delay(options.RequestDelayMilliseconds, ct);
                    return bytes;
                }

                Console.Error.WriteLine($"  попытка {attempt} для {url}: HTTP {(int)response.StatusCode}");
            }
            catch (HttpRequestException ex)
            {
                Console.Error.WriteLine($"  попытка {attempt} для {url}: {ex.Message}");
            }

            await Task.Delay(options.RequestDelayMilliseconds * attempt, ct);
        }

        return null;
    }
}
