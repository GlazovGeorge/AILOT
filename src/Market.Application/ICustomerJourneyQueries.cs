using Market.Domain;

namespace Market.Application;

/// <summary>
/// Хронология событий клиента, собранная из уже существующих таблиц (клиент, заказы, история
/// статусов заказов, журнал действий консоли) — без новой таблицы событий. Тексты сообщений и
/// персональные данные (почта, телефон) в хронологию не попадают, только идентификаторы и статусы.
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface ICustomerJourneyQueries
{
    /// <summary>Клиенты по последнему действию, свежие сверху — экран «Путь клиента».</summary>
    Task<Paged<CustomerJourneySummary>> ListCustomersAsync(int page, CancellationToken cancellationToken);

    /// <summary>
    /// Хронология одного клиента. <paramref name="from"/>/<paramref name="to"/> — включительно
    /// по обеим границам; <paramref name="types"/> — пусто или <c>null</c> означает «все типы».
    /// Пустой результат может означать как отсутствие событий, так и то, что клиента с таким
    /// идентификатором нет — вызывающая сторона уже знает это по <see cref="ICustomerConsoleService.GetAsync"/>.
    /// </summary>
    Task<IReadOnlyList<CustomerJourneyEvent>> ForCustomerAsync(
        int customerId, DateOnly? from, DateOnly? to, IReadOnlyCollection<CustomerJourneyEventType>? types,
        CancellationToken cancellationToken);
}

/// <summary>Тип события хронологии — источник, из которого оно собрано.</summary>
public enum CustomerJourneyEventType
{
    CustomerCreated,
    OrderPlaced,
    OrderStatusChanged,
    ConsoleAction,
}

/// <summary>
/// Одно событие хронологии. Поля, специфичные для заказа (<see cref="OrderId"/>,
/// <see cref="OrderNumber"/>, <see cref="FromStatus"/>, <see cref="ToStatus"/>), заполнены только
/// у <see cref="CustomerJourneyEventType.OrderPlaced"/>/<see cref="CustomerJourneyEventType.OrderStatusChanged"/>;
/// <see cref="AuditDescription"/> — только у <see cref="CustomerJourneyEventType.ConsoleAction"/>
/// (готовый текст из журнала, без ПДн по тем же правилам, что сам журнал).
/// </summary>
public sealed record CustomerJourneyEvent(
    CustomerJourneyEventType Type, DateTime AtUtc, int? OrderId, string? OrderNumber,
    OrderStatus? FromStatus, OrderStatus? ToStatus, string? AuditDescription);

/// <summary>Строка списка клиентов по последнему действию.</summary>
public sealed record CustomerJourneySummary(
    int CustomerId, string Name, DateTime LastActionAtUtc, CustomerJourneyEventType LastActionType);
