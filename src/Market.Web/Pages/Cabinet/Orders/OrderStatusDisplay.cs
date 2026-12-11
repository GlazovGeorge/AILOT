using Market.Domain;

namespace Market.Web.Pages.Cabinet.Orders;

/// <summary>Название статуса заказа для экрана — домен работает с <see cref="OrderStatus"/> напрямую.</summary>
internal static class OrderStatusDisplay
{
    public static string Name(OrderStatus status) => status switch
    {
        OrderStatus.New => "Новый",
        OrderStatus.Accepted => "Принят",
        OrderStatus.Completed => "Выполнен",
        OrderStatus.Cancelled => "Отменён",
        _ => status.ToString(),
    };
}
