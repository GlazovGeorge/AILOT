using Market.Domain;

namespace Market.Application;

/// <summary>
/// Строка корзины, пересчитанная сервером из БД — цену, наличие и продавца товара браузер
/// не задаёт, только запрашивает. Недоступная позиция (снятый с продажи товар, неактивный
/// продавец, удалённый вариант, нулевой остаток) остаётся строкой с человекочитаемой причиной
/// в <see cref="Reason"/> — не исключается молча. <see cref="UnitKopecks"/> — уже цена со
/// скидкой (<see cref="Product.PriceAt"/>), <see cref="ListPriceKopecks"/> — цена без скидки,
/// равна <see cref="UnitKopecks"/>, если скидка не действует.
/// </summary>
public sealed record CartLine(
    int ProductId,
    int? VariantId,
    string ProductName,
    string? VariantName,
    string Sku,
    Slug ProductSlug,
    ProductImage? MainImage,
    long UnitKopecks,
    long ListPriceKopecks,
    long DiscountKopecks,
    int Quantity,
    long TotalKopecks,
    int SellerId,
    string SellerName,
    Slug SellerSlug,
    bool Available,
    string? Reason,
    string? AvailabilityNote = null,
    string SellerPaymentTerms = "",
    string SellerDeliveryTerms = "");
