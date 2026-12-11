namespace Market.Web.Formatting;

/// <summary>
/// Зона показа моментов времени человеку — Europe/Moscow, UTC+3 без перехода на летнее
/// время. Хранение остаётся UTC как есть (DATABASE.md); эта зона только для отображения.
/// </summary>
public static class ProjectTimeZone
{
    /// <summary>«Europe/Moscow» на Linux, «Russian Standard Time» на Windows — тот же час, разные системные идентификаторы.</summary>
    public static readonly TimeZoneInfo Value = Resolve();

    /// <summary>Подпись зоны для экрана — фиксированный текст, не зависит от системного DisplayName.</summary>
    public const string DisplayLabel = "МСК (UTC+3)";

    /// <summary>Переводит момент из UTC в зону проекта для показа человеку.</summary>
    public static DateTime ToProjectTime(this DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Value);

    /// <summary>Переводит календарную дату/время зоны проекта в момент UTC — обратная операция для границ периода.</summary>
    public static DateTime ToUtc(this DateTime projectLocal) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(projectLocal, DateTimeKind.Unspecified), Value);

    private static TimeZoneInfo Resolve()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
        }
    }
}
