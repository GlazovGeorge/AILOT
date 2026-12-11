namespace Market.Web.Options;

/// <summary>
/// Имя площадки и слоган — конфигурация, не литералы в разметке: имя площадки
/// окончательно не выбрано и должно меняться без правки кода.
/// </summary>
public sealed class SiteOptions
{
    /// <summary>Полное название площадки — в шапке и заголовке страницы.</summary>
    public string BrandName { get; set; } = string.Empty;

    /// <summary>Короткое название — там, где полному не хватает места (подвал, мобильная шапка).</summary>
    public string BrandShortName { get; set; } = string.Empty;

    /// <summary>Слоган по умолчанию для мета-описания страниц, которые своего не задали.</summary>
    public string TagLine { get; set; } = string.Empty;

    /// <summary>
    /// Адрес корпоративного сайта компании (отдельный проект — эта площадка только ссылается
    /// на него) — задан, показывается ссылкой «Сайт компании» в подвале витрины; пуст, ссылки нет.
    /// </summary>
    public string? CorporateUrl { get; set; }

    /// <summary>
    /// Текст плашки о куках — задан, витрина показывает плашку внизу окна; пуст, плашки нет
    /// (честное «текста ещё нет», а не формулировка, придуманная в коде).
    /// </summary>
    public string CookieNoticeText { get; set; } = string.Empty;

    /// <summary>
    /// Адрес страницы политики для плашки о куках — путь сайта («/page/…») или полный http(s)-адрес;
    /// пуст, плашка без ссылки. Небезопасное значение (<c>javascript:</c> и т. п.) не выводится.
    /// </summary>
    public string? CookieNoticePolicyUrl { get; set; }

    /// <summary>Путь к логотипу площадки — задан, шапка показывает изображение; пуст, только текст.</summary>
    public string? LogoPath { get; set; }
}
