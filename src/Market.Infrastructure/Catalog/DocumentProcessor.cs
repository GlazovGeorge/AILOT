namespace Market.Infrastructure.Catalog;

/// <summary>
/// Сохраняет документы товара на диске — PDF, проверенный по сигнатуре файла, не по расширению
/// (тем же духом, что <see cref="ImageProcessor"/> проверяет изображение попыткой его разобрать,
/// а не по имени файла). Своего мнения о корне каталога изображений не имеет — тот же
/// <c>imagesRoot</c>, что у фото товара, передаёт вызывающая сторона.
/// </summary>
public sealed class DocumentProcessor
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    /// <summary>Первые байты файла — действительно ли начало PDF.</summary>
    public static bool IsPdf(byte[] content) =>
        content.Length >= PdfSignature.Length && content.AsSpan(0, PdfSignature.Length).SequenceEqual(PdfSignature);

    /// <summary>
    /// Сохраняет файл под каталогом товара (<c>d/&lt;productSlug&gt;/</c>), имя файла — случайное:
    /// заголовок для покупателя хранится отдельно (<see cref="Domain.ProductDocument.Title"/>),
    /// имени файла на диске доверять для этого нельзя (может быть чужим/повторяющимся).
    /// </summary>
    public string Save(byte[] content, string imagesRoot, string productSlug)
    {
        var relativePath = $"d/{productSlug}/{Guid.NewGuid():N}.pdf";
        var fullPath = ToFullPath(imagesRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllBytes(fullPath, content);
        return relativePath;
    }

    /// <summary>Удаляет файл с диска, если он есть.</summary>
    public void Delete(string imagesRoot, string relativePath)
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
