using Market.Domain;

namespace Market.Web.Media;

/// <summary>
/// Строит публичные адреса фотографии товара из <see cref="ProductImage"/> — единственное место,
/// которое знает конвенцию путей (префикс <c>/i/</c>, превью — тот же путь с суффиксом
/// <c>-preview</c> перед расширением, заведённую импортом). Нет фотографии — оба адреса
/// указывают на локальную заглушку «фото нет».
/// </summary>
public static class ProductImageUrl
{
    private const string FallbackUrl = "/img/no-photo.svg";

    /// <summary>Адрес карточного размера (или заглушка, если фотографии нет).</summary>
    public static string Card(ProductImage? image) =>
        image is null ? FallbackUrl : $"/i/{image.FilePath}";

    /// <summary>Адрес превью-размера (или заглушка, если фотографии нет).</summary>
    public static string Preview(ProductImage? image)
    {
        if (image is null)
        {
            return FallbackUrl;
        }

        var dot = image.FilePath.LastIndexOf('.');
        return dot < 0
            ? $"/i/{image.FilePath}-preview"
            : $"/i/{image.FilePath[..dot]}-preview{image.FilePath[dot..]}";
    }
}
