namespace Market.Web.Media;

/// <summary>
/// Публичный адрес логотипа продавца — единственное место, знающее конвенцию пути (префикс
/// <c>/i/</c>). Логотипа нет — <c>null</c>: разметка решает сама, каким инициалом заменить.
/// </summary>
public static class SellerLogoUrl
{
    public static string? Url(string? logoPath) => string.IsNullOrEmpty(logoPath) ? null : $"/i/{logoPath}";
}
