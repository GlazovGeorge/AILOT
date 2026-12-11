namespace Market.Domain;

/// <summary>
/// Документ товара — инструкция, паспорт, сертификат: PDF-файл с названием, которое видит
/// покупатель на карточке. Создаётся только через <see cref="Product.AddDocument"/>.
/// </summary>
public sealed class ProductDocument
{
    private ProductDocument()
    {
    }

    internal ProductDocument(Product product, string title, string filePath, long sizeBytes, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Название документа не может быть пустым.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь файла не может быть пустым.", nameof(filePath));
        }

        if (sizeBytes <= 0)
        {
            throw new ArgumentException("Размер файла должен быть положительным.", nameof(sizeBytes));
        }

        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        Product = product ?? throw new ArgumentNullException(nameof(product));
        Title = title;
        FilePath = filePath;
        SizeBytes = sizeBytes;
        DisplayOrder = displayOrder;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор товара-владельца.</summary>
    public int ProductId { get; private set; }

    /// <summary>Товар, которому принадлежит документ.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Название документа, видимое покупателю («Инструкция», «Сертификат соответствия»).</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Путь файла на диске (от корня каталога изображений товара).</summary>
    public string FilePath { get; private set; } = string.Empty;

    /// <summary>Размер файла в байтах — для подписи ссылки на карточке.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Порядок показа среди других документов товара.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>Меняет порядок показа — используется только для перестановки внутри товара
    /// (<see cref="Product.MoveDocumentUp"/>/<see cref="Product.MoveDocumentDown"/>).</summary>
    internal void SetDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        DisplayOrder = displayOrder;
    }
}
