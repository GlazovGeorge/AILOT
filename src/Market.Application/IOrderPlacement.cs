using Market.Domain;

namespace Market.Application;

/// <summary>
/// Превращает корзину в заказы: расщепляет по продавцам и пишет всё оформление в одной
/// транзакции. Реализация — <c>Market.Infrastructure</c>, вызывающая сторона — страница
/// оформления заказа.
/// </summary>
public interface IOrderPlacement
{
    /// <summary>
    /// Пересчитывает состав по БД и создаёт по одному заказу на каждого продавца корзины,
    /// с общим <see cref="PlacedCheckout.Reference"/>. Цену, наличие и принадлежность продавцу
    /// сервер берёт из БД — от <paramref name="items"/> нужны только идентификаторы и количества.
    /// </summary>
    /// <param name="customerId">
    /// Клиентская запись вошедшего покупателя (взята из его сессии, не из формы) — заказ
    /// привязывается к ней сразу, момент согласия берётся из записи клиента, а привязка
    /// через <see cref="ICustomerDirectory"/> не выполняется. <c>null</c> — гостевое оформление,
    /// поведение не меняется.
    /// </param>
    /// <param name="reference">
    /// Ссылка оформления, выданная форме при открытии: повторная отправка той же формы
    /// (F5, двойной клик) возвращает уже созданные заказы, не создаёт вторые и не расходует
    /// промокод дважды. <c>Guid.Empty</c> — выдать новую.
    /// </param>
    /// <param name="promoCode">Слово промокода с формы, либо пусто; проверяется и применяется здесь же, в транзакции заказа.</param>
    /// <exception cref="PromoCodeRejectedException">Промокод не найден, недействителен или исчерпан.</exception>
    Task<PlacedCheckout> PlaceAsync(
        CustomerContact contact, IReadOnlyList<CartItem> items, int? customerId, Guid reference, string? promoCode,
        CancellationToken cancellationToken);
}

/// <summary>Одна позиция корзины на входе оформления — идентификаторы и количество, не цена.</summary>
public sealed record CartItem(int ProductId, int? VariantId, int Quantity);

/// <summary>Один заказ результата оформления — то, что показывается на странице «заказ принят».</summary>
public sealed record PlacedOrder(string Number, string SellerName, long TotalKopecks);

/// <summary>Результат оформления — все заказы, родившиеся из одной корзины.</summary>
public sealed record PlacedCheckout(Guid Reference, IReadOnlyList<PlacedOrder> Orders);
