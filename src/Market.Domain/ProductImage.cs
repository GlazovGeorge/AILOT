namespace Market.Domain;

/// <summary>
/// Фотография товара. Ширина и высота хранятся вместе с файлом, чтобы разметка витрины
/// могла задать <c>width</c>/<c>height</c> и не прыгать при загрузке. Создаётся только через
/// <see cref="Product.AddImage"/>.
/// </summary>
public sealed class ProductImage
{
    private ProductImage()
    {
    }

    internal ProductImage(Product product, int displayOrder, string filePath, int width, int height)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь файла не может быть пустым.", nameof(filePath));
        }

        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        if (width <= 0 || height <= 0)
        {
            throw new ArgumentException("Ширина и высота изображения должны быть положительными.", nameof(width));
        }

        Product = product ?? throw new ArgumentNullException(nameof(product));
        DisplayOrder = displayOrder;
        FilePath = filePath;
        Width = width;
        Height = height;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор товара-владельца.</summary>
    public int ProductId { get; private set; }

    /// <summary>Товар, которому принадлежит изображение.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Порядок показа среди других фотографий товара.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>Путь файла изображения.</summary>
    public string FilePath { get; private set; } = string.Empty;

    /// <summary>Ширина в пикселях.</summary>
    public int Width { get; private set; }

    /// <summary>Высота в пикселях.</summary>
    public int Height { get; private set; }

    /// <summary>Меняет порядок показа — используется только для перестановки внутри товара
    /// (<see cref="Product.MoveImageUp"/>/<see cref="Product.MoveImageDown"/>).</summary>
    internal void SetDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        DisplayOrder = displayOrder;
    }

    internal void UpdateDetails(string filePath, int width, int height)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь файла не может быть пустым.", nameof(filePath));
        }

        if (width <= 0 || height <= 0)
        {
            throw new ArgumentException("Ширина и высота изображения должны быть положительными.", nameof(width));
        }

        FilePath = filePath;
        Width = width;
        Height = height;
    }
}
