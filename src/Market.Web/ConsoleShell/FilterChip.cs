namespace Market.Web.ConsoleShell;

/// <summary>Один активный фильтр списка консоли, снимаемый отдельной ссылкой без потери прочих.</summary>
public sealed record FilterChip(string Label, string RemoveUrl);

/// <summary>Строка поиска списка консоли — поиск по явному действию (кнопка), не вживую.</summary>
public sealed record ListSearchViewModel(string? Query, string Placeholder);

/// <summary>Один столбец таблицы консоли. <see cref="SortKey"/> — пусто, если столбец не сортируется.</summary>
public sealed record TableColumn(string Header, string? SortKey = null);
