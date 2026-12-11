using ImageMagick;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Catalog;

/// <summary>
/// Перекодирует фотографии в WebP двух размеров — карточка (канонический размер, путь и
/// ширина/высота которого записываются в <c>ProductImage</c>) и превью (тот же путь с суффиксом
/// <c>-preview</c>, для списков; в БД отдельной записью не хранится — конвенция имени файла).
/// Общий для импорта каталога и загрузки фотографий из кабинета продавца — обе стороны отдают
/// свой каталог изображений явно (<paramref name="imagesRoot"/> в каждом вызове), а не хранят его
/// в самом процессоре: у импорта и у веб-приложения разные источники этого пути.
/// </summary>
public sealed class ImageProcessor(IOptions<ImageProcessingOptions> options)
{
    /// <summary>Путь (от корня каталога изображений) и размеры карточной версии.</summary>
    public sealed record Result(string RelativePath, int Width, int Height);

    /// <summary>Обрабатывает фотографию товара. <c>null</c> — оригинал не распознан как изображение.</summary>
    public Result? ProcessProductImage(byte[] original, string imagesRoot, string productSlug, string baseName) =>
        Process(original, imagesRoot, $"p/{productSlug}", baseName);

    /// <summary>Удаляет оба файла фотографии (карточку и превью) с диска, если они есть.</summary>
    public void DeleteFiles(string imagesRoot, string cardRelativePath)
    {
        DeleteIfExists(imagesRoot, cardRelativePath);

        var previewRelativePath = WithPreviewSuffix(cardRelativePath);
        DeleteIfExists(imagesRoot, previewRelativePath);
    }

    /// <summary>
    /// Обрабатывает изображение баннера — один размер, без пары «карточка/превью» (баннер
    /// показывается целиком на одном месте, второго размера ему не нужно).
    /// </summary>
    public string? ProcessBannerImage(byte[] original, string imagesRoot, string baseName) =>
        ProcessSingle(original, imagesRoot, $"b/{baseName}.webp", options.Value.BannerImageMaxSide);

    /// <summary>Обрабатывает логотип площадки — один файл, путь не привязан к товару/баннеру.</summary>
    public string? ProcessLogoImage(byte[] original, string imagesRoot, string baseName) =>
        ProcessSingle(original, imagesRoot, $"site/{baseName}.webp", options.Value.LogoImageMaxSide);

    /// <summary>
    /// Обрабатывает логотип продавца — тот же размер, что у логотипа площадки, свой каталог
    /// (<c>s/</c>), имя файла — slug продавца: у продавца ровно один логотип, второй файл с тем же
    /// именем просто перезаписывает первый, отдельного удаления старого не требуется.
    /// </summary>
    public string? ProcessSellerLogoImage(byte[] original, string imagesRoot, string sellerSlug) =>
        ProcessSingle(original, imagesRoot, $"s/{sellerSlug}.webp", options.Value.LogoImageMaxSide);

    /// <summary>Удаляет один файл изображения с диска, если он есть — баннер и логотип не несут пары.</summary>
    public void DeleteFile(string imagesRoot, string relativePath) => DeleteIfExists(imagesRoot, relativePath);

    private string? ProcessSingle(byte[] original, string imagesRoot, string relativePath, int maxSide)
    {
        try
        {
            using var source = new MagickImage(original);
            ResizeToFit(source, maxSide);
            SaveWebP(source, imagesRoot, relativePath, options.Value.WebPQuality);
            return relativePath;
        }
        catch (MagickException)
        {
            return null;
        }
    }

    private Result? Process(byte[] original, string imagesRoot, string relativeDir, string baseName)
    {
        var settings = options.Value;
        try
        {
            using var source = new MagickImage(original);

            using var card = source.Clone();
            ResizeToFit(card, settings.CardImageMaxSide);
            var cardRelativePath = $"{relativeDir}/{baseName}.webp";
            SaveWebP(card, imagesRoot, cardRelativePath, settings.WebPQuality);

            using var preview = source.Clone();
            ResizeToFit(preview, settings.PreviewImageMaxSide);
            SaveWebP(preview, imagesRoot, WithPreviewSuffix(cardRelativePath), settings.WebPQuality);

            return new Result(cardRelativePath, (int)card.Width, (int)card.Height);
        }
        catch (MagickException)
        {
            return null;
        }
    }

    private static string WithPreviewSuffix(string cardRelativePath) =>
        cardRelativePath[..^".webp".Length] + "-preview.webp";

    private static void ResizeToFit(IMagickImage<byte> image, int maxSide)
    {
        var geometry = new MagickGeometry((uint)maxSide, (uint)maxSide) { Greater = true };
        image.Resize(geometry);
    }

    private static void SaveWebP(IMagickImage<byte> image, string imagesRoot, string relativePath, int quality)
    {
        var fullPath = ToFullPath(imagesRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        image.Format = MagickFormat.WebP;
        image.Quality = (uint)quality;
        image.Write(fullPath);
    }

    private static void DeleteIfExists(string imagesRoot, string relativePath)
    {
        var fullPath = ToFullPath(imagesRoot, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static string ToFullPath(string imagesRoot, string relativePath) =>
        Path.Combine(imagesRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
