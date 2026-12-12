using Ailot.Application;

namespace Ailot.Web.ConsoleShell;

/// <summary>Один ключ права в матрице — код и русская подпись действия.</summary>
public sealed record ConsolePermissionOption(string Key, string Label);

/// <summary>Раздел матрицы прав — ключи <see cref="ConsolePermissions"/>, сгруппированные по префиксу до точки.</summary>
public sealed record ConsolePermissionSection(string Key, string Label, IReadOnlyList<ConsolePermissionOption> Permissions);

/// <summary>
/// Подписи для матрицы прав ролей — карточка сама не заводит раздельных «разделов» в
/// <see cref="ConsolePermissions"/>, здесь префикс ключа до точки становится разделом.
/// </summary>
public static class ConsolePermissionCatalog
{
    private static readonly Dictionary<string, string> SectionLabels = new()
    {
        ["team"] = "Команда и права",
        ["audit"] = "Журнал действий",
        ["customers"] = "Заказчики",
        ["orders"] = "Заявки",
        ["products"] = "Решения",
        ["sellers"] = "Разработчики",
        ["categories"] = "Направления",
        ["pages"] = "Страницы",
        ["settings"] = "Настройки",
        ["design"] = "Дизайн",
        ["reviews"] = "Отзывы",
        ["questions"] = "Вопросы о товаре",
        ["dictionaries"] = "Словари",
        ["promo"] = "Баннеры и подборки",
        ["referrals"] = "Реферальные программы",
        ["jobs"] = "Фоновые операции",
        ["reports"] = "Отчёты",
        ["seo"] = "SEO площадки",
    };

    private static readonly Dictionary<string, string> ActionLabels = new()
    {
        ["manage"] = "Управление",
        ["view"] = "Просмотр",
        ["edit"] = "Правка",
        ["delete"] = "Удаление",
        ["export"] = "Экспорт",
        ["hide"] = "Скрытие",
        ["verify"] = "Проверка",
        ["block"] = "Блокировка",
        ["clear"] = "Очистка",
        ["moderate"] = "Модерация",
        ["retry"] = "Повтор",
    };

    public static IReadOnlyList<ConsolePermissionSection> Sections { get; } = ConsolePermissions.All
        .GroupBy(key => key.Split('.')[0])
        .Select(g => new ConsolePermissionSection(
            g.Key,
            SectionLabels.GetValueOrDefault(g.Key, g.Key),
            g.Select(key => new ConsolePermissionOption(key, ActionLabels.GetValueOrDefault(key.Split('.')[1], key))).ToList()))
        .ToList();
}
