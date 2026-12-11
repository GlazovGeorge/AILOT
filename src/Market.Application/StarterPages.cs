namespace Market.Application;

/// <summary>
/// Адреса информационных страниц, которые площадка заводит на старте и на которые ссылается
/// подвал и шапка. Страница по адресу может быть отключена владельцем — ссылка тогда не выводится.
/// </summary>
public static class StarterPages
{
    public const string HowToBuy = "kak-kupit";
    public const string DeliveryAndPayment = "dostavka-i-oplata";
    public const string ForSellers = "prodavtsam";
    public const string Faq = "faq";

    /// <summary>Все стартовые адреса — чтобы подвал отличал их от страниц, заведённых владельцем.</summary>
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        HowToBuy, DeliveryAndPayment, ForSellers, Faq,
    };
}
