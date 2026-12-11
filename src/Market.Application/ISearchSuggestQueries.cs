namespace Market.Application;

/// <summary>
/// Подсказки строки поиска шапки — товары, категории, продавцы по началу слова. Только
/// активные и видимые записи, никаких персональных данных покупателя. Реализация —
/// в <c>Market.Infrastructure</c>.
/// </summary>
public interface ISearchSuggestQueries
{
    /// <summary>
    /// До пяти товаров, трёх категорий и трёх продавцов, чьё название начинается с
    /// <paramref name="query"/> или содержит слово, начинающееся с него. Пустой запрос не
    /// вызывается — решает конечная точка.
    /// </summary>
    Task<SearchSuggestions> SuggestAsync(string query, CancellationToken cancellationToken);
}

/// <summary>Одна подсказка — название и slug для построения ссылки на стороне вызывающего.</summary>
public sealed record SearchSuggestion(string Name, string Slug);

/// <summary>Три группы подсказок под строкой поиска.</summary>
public sealed record SearchSuggestions(
    IReadOnlyList<SearchSuggestion> Products,
    IReadOnlyList<SearchSuggestion> Categories,
    IReadOnlyList<SearchSuggestion> Sellers);
