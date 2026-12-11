namespace Market.Web.Pages.Cabinet.Products;

/// <summary>
/// Поля формы товара, общие для создания и правки. Пустые/незаполненные поля намеренно
/// допускают <c>null</c> (не non-nullable <c>string</c>/<c>int</c>) — иначе ASP.NET Core неявно
/// требует их заполнения ещё на уровне биндинга, с английским текстом ошибки поверх понятного
/// сообщения доменного слоя (та же ловушка, что нашлась при саморегистрации продавца).
/// </summary>
public sealed class ProductFormInputModel
{
    public string? Name { get; set; }

    public string? Sku { get; set; }

    public string? Slug { get; set; }

    public int? CategoryId { get; set; }

    public string? ShortDescription { get; set; }

    public string? DescriptionHtml { get; set; }

    /// <summary>Цена в рублях, как ввёл продавец — «12,5» и «12.50» равнозначны (см. <c>RublesToKopecks</c>).</summary>
    public string? Price { get; set; }

    public int? StockQuantity { get; set; }

    /// <summary>«InStock» — со склада (по остатку), «MadeToOrder» — под заказ.</summary>
    public string? Availability { get; set; }

    /// <summary>Срок изготовления или отгрузки в днях; пусто — не назван.</summary>
    public int? LeadTimeDays { get; set; }

    /// <summary>Производитель товара — свободный текст; пусто — не указан.</summary>
    public string? Manufacturer { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Токен параллельного редактирования (задача правки) — на создании не используется,
    /// значение по умолчанию форма создания не отправляет и не читает.
    /// </summary>
    public uint RowVersion { get; set; }
}
