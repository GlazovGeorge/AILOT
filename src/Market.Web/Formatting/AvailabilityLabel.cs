using Market.Domain;

namespace Market.Web.Formatting;

/// <summary>
/// Единственное место, где наличие и срок превращаются в текст витрины: плитка, карточка,
/// кабинет показывают одно и то же слово для одного и того же состояния.
/// </summary>
public static class AvailabilityLabel
{
    /// <summary>«В наличии» / «Под заказ» / «Нет в наличии», при названном сроке — с ним.</summary>
    public static string For(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (product.Availability == AvailabilityMode.MadeToOrder)
        {
            return product.LeadTimeDays is int made ? $"Под заказ · изготовление {made} дн." : "Под заказ";
        }

        if (product.StockQuantity <= 0)
        {
            return "Нет в наличии";
        }

        return product.LeadTimeDays is int ship ? $"В наличии · отгрузка {ship} дн." : "В наличии";
    }

    /// <summary>То же для строки кабинета — по полям записи списка, без сущности.</summary>
    public static string For(AvailabilityMode availability, int stockQuantity, int? leadTimeDays)
    {
        if (availability == AvailabilityMode.MadeToOrder)
        {
            return leadTimeDays is int made ? $"под заказ, {made} дн." : "под заказ";
        }

        return stockQuantity > 0 ? "со склада" : "нет";
    }

    /// <summary>Класс-модификатор для строки наличия: доступно или нет — цветом только усиливается слово.</summary>
    public static string Modifier(Product product) => product.IsOrderable ? "is-orderable" : "is-out";

    /// <summary>
    /// Имя иконки строки наличия в спрайте <c>/img/icons.svg</c>: у каждого из трёх слов свой знак,
    /// чтобы «под заказ» не читалось как «в наличии» по одному цвету.
    /// </summary>
    public static string Icon(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (product.Availability == AvailabilityMode.MadeToOrder)
        {
            return "made-to-order";
        }

        return product.StockQuantity > 0 ? "in-stock" : "out-of-stock";
    }
}
