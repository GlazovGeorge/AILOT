using Market.Application;

namespace Market.Web.Search;

/// <summary>Ответ `/search/suggest` — три группы подсказок с готовыми ссылками на страницу.</summary>
public sealed record SearchSuggestResponse(
    IReadOnlyList<SearchSuggestItem> Products,
    IReadOnlyList<SearchSuggestItem> Categories,
    IReadOnlyList<SearchSuggestItem> Sellers)
{
    public static readonly SearchSuggestResponse Empty = new([], [], []);

    public static SearchSuggestResponse From(SearchSuggestions suggestions) => new(
        suggestions.Products.Select(p => new SearchSuggestItem(p.Name, $"/product/{p.Slug}")).ToList(),
        suggestions.Categories.Select(c => new SearchSuggestItem(c.Name, $"/category/{c.Slug}")).ToList(),
        suggestions.Sellers.Select(s => new SearchSuggestItem(s.Name, $"/seller/{s.Slug}")).ToList());
}

/// <summary>Одна подсказка списка — подпись и адрес страницы.</summary>
public sealed record SearchSuggestItem(string Name, string Url);
