namespace Ailot.Application;

/// <summary>
/// Каталог ключей прав консоли — гранулярная модель по разделам (ТЗ раздел 4). Сервер проверяет
/// права по этим ключам независимо от разметки; список расширяют феатурные карточки, заводящие
/// новый раздел, не эта карточка.
/// </summary>
public static class ConsolePermissions
{
    public const string TeamManage = "team.manage";

    public const string AuditView = "audit.view";
    public const string AuditClear = "audit.clear";

    public const string CustomersView = "customers.view";
    public const string CustomersEdit = "customers.edit";
    public const string CustomersDelete = "customers.delete";
    public const string CustomersBlock = "customers.block";

    public const string OrdersView = "orders.view";
    public const string OrdersEdit = "orders.edit";
    public const string OrdersExport = "orders.export";

    public const string ProductsView = "products.view";
    public const string ProductsHide = "products.hide";
    public const string ProductsVerify = "products.verify";
    public const string ProductsEdit = "products.edit";
    public const string ProductsDelete = "products.delete";

    public const string SellersView = "sellers.view";
    public const string SellersBlock = "sellers.block";

    /// <summary>Правка карточки разработчика и решения по его заявке: создание, изменение, проверка.</summary>
    public const string SellersManage = "sellers.manage";

    public const string CategoriesEdit = "categories.edit";
    public const string PagesEdit = "pages.edit";

    public const string SettingsView = "settings.view";
    public const string SettingsEdit = "settings.edit";

    public const string DesignView = "design.view";
    public const string DesignEdit = "design.edit";

    public const string ReviewsModerate = "reviews.moderate";

    public const string QuestionsDelete = "questions.delete";

    public const string DictionariesEdit = "dictionaries.edit";

    public const string PromoEdit = "promo.edit";

    public const string ReferralsEdit = "referrals.edit";

    public const string JobsRetry = "jobs.retry";

    /// <summary>Section permission of the background operations console (matches the console catalog).</summary>
    public const string Jobs = "jobs";

    public const string ReportsView = "reports.view";

    public const string SeoEdit = "seo.edit";

    /// <summary>Все ключи разом — сид защищённой роли «Администратор» выдаёт их целиком.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        TeamManage,
        AuditView, AuditClear,
        CustomersView, CustomersEdit, CustomersDelete, CustomersBlock,
        OrdersView, OrdersEdit, OrdersExport,
        ProductsView, ProductsHide, ProductsVerify, ProductsEdit, ProductsDelete,
        SellersView, SellersBlock, SellersManage,
        CategoriesEdit, PagesEdit,
        SettingsView, SettingsEdit,
        DesignView, DesignEdit,
        ReviewsModerate,
        QuestionsDelete,
        DictionariesEdit,
        PromoEdit,
        ReferralsEdit,
        JobsRetry,
        Jobs,
        ReportsView,
        SeoEdit,
    ];
}
