using Market.Domain;

namespace Market.Application;

/// <summary>Привязывает оформленные заказы к клиентской базе — по нормализованным почте/телефону.</summary>
public interface ICustomerDirectory
{
    /// <summary>
    /// Привязывает контакты покупателя к заказам оформления. Вызывается после фиксации транзакции —
    /// неудача привязки, как и письма, не отменяет заказ.
    /// </summary>
    Task AttachAsync(CustomerContact contact, IReadOnlyList<int> orderIds, CancellationToken cancellationToken);

    /// <summary>
    /// Одноразовая привязка заказов, у которых ещё нет клиента, — той же логикой подбора/создания,
    /// что и <see cref="AttachAsync"/>. Идемпотентна: повторный прогон не находит непривязанных
    /// заказов и ничего не меняет.
    /// </summary>
    Task BackfillAsync(CancellationToken cancellationToken);
}
