namespace Market.Infrastructure.Catalog;

/// <summary>Настройки перекодирования фотографий товара. Раздел конфигурации <c>Media</c>.</summary>
public sealed class ImageProcessingOptions
{
    /// <summary>Максимальная сторона карточного изображения, px.</summary>
    public int CardImageMaxSide { get; set; } = 1200;

    /// <summary>Максимальная сторона превью изображения, px.</summary>
    public int PreviewImageMaxSide { get; set; } = 400;

    /// <summary>Качество кодирования WebP (0–100).</summary>
    public int WebPQuality { get; set; } = 82;

    /// <summary>Максимальный размер одного загружаемого файла, байт.</summary>
    public long MaxUploadBytes { get; set; } = 10 * 1024 * 1024;

    /// <summary>Максимальное число фотографий на товар.</summary>
    public int MaxImagesPerProduct { get; set; } = 20;

    /// <summary>Максимальная сторона изображения баннера, px — баннеры шире карточки товара.</summary>
    public int BannerImageMaxSide { get; set; } = 1600;

    /// <summary>Максимальная сторона логотипа площадки, px — в шапке ему нужно немного.</summary>
    public int LogoImageMaxSide { get; set; } = 240;
}
