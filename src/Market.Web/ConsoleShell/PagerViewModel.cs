namespace Market.Web.ConsoleShell;

/// <summary>
/// Размеры страницы списков консоли — раздел 40 текстового ТЗ: 25/50/100/200, по умолчанию 50.
/// </summary>
public static class ConsolePageSizes
{
    public static readonly IReadOnlyList<int> Options = [25, 50, 100, 200];

    public const int Default = 50;

    /// <summary>Приводит присланный размер страницы к одному из допустимых, иначе — значение по умолчанию.</summary>
    public static int Normalize(int? requested) => requested is { } value && Options.Contains(value) ? value : Default;
}

/// <summary>
/// Состояние пагинации одного списка консоли — сколько страниц, что показано сейчас,
/// и как построить ссылку на другую страницу/размер без потери прочих GET-параметров.
/// </summary>
public sealed class PagerViewModel
{
    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public required int TotalCount { get; init; }

    /// <summary>Строит адрес той же страницы списка с указанными переопределёнными параметрами.</summary>
    public required Func<int?, int?, string> BuildUrl { get; init; }

    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;
}
