namespace Market.Application;

/// <summary>
/// Запрошенная строка корзины — только идентификаторы и количество, как их прислал браузер.
/// Имени, цены и продавца здесь нет: их подставляет <see cref="ICartPricingService"/> из БД.
/// </summary>
public sealed record CartLineRequest(int ProductId, int? VariantId, int Quantity);
