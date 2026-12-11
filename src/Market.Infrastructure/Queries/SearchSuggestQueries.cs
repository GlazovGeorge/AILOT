using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Queries;

/// <inheritdoc cref="ISearchSuggestQueries"/>
internal sealed class SearchSuggestQueries(MarketDbContext db) : ISearchSuggestQueries
{
    private const int ProductLimit = 5;
    private const int CategoryLimit = 3;
    private const int SellerLimit = 3;

    public async Task<SearchSuggestions> SuggestAsync(string query, CancellationToken cancellationToken)
    {
        // Начало строки или начало отдельного слова внутри неё — «юрка» находит и «ЮРКА 1.2»,
        // и «Детектор ЮРКА»; простой ILike, не полнотекстовый поиск (это подсказки, не выдача).
        var startPattern = EscapeLike(query) + "%";
        var wordPattern = "% " + EscapeLike(query) + "%";

        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && !p.HiddenByOwner && p.Seller.State == SellerState.Active)
            .Where(p => EF.Functions.ILike(p.Name, startPattern, @"\") || EF.Functions.ILike(p.Name, wordPattern, @"\"))
            .OrderBy(p => p.Name)
            .Take(ProductLimit)
            .Select(p => new SearchSuggestion(p.Name, p.Slug.Value))
            .ToListAsync(cancellationToken);

        var categories = await db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .Where(c => EF.Functions.ILike(c.Name, startPattern, @"\") || EF.Functions.ILike(c.Name, wordPattern, @"\"))
            .OrderBy(c => c.Name)
            .Take(CategoryLimit)
            .Select(c => new SearchSuggestion(c.Name, c.Slug.Value))
            .ToListAsync(cancellationToken);

        var sellers = await db.Sellers.AsNoTracking()
            .Where(s => s.State == SellerState.Active)
            .Where(s => EF.Functions.ILike(s.Name, startPattern, @"\") || EF.Functions.ILike(s.Name, wordPattern, @"\"))
            .OrderBy(s => s.Name)
            .Take(SellerLimit)
            .Select(s => new SearchSuggestion(s.Name, s.Slug.Value))
            .ToListAsync(cancellationToken);

        return new SearchSuggestions(products, categories, sellers);
    }

    // Тот же приём, что CatalogQueries.SearchAsync и соседи — отдельная копия, не общий метод.
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
