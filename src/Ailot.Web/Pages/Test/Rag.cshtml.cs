using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// RAG search over the demo knowledge base: the confirmed cases, the solution cards and the executors.
/// The answer is a ranked list of the documents with the matched terms and the links to the sources; the
/// prototype has no vector embeddings, the match is transparent.
/// </summary>
public sealed class RagModel(AilotDbContext db) : PageModel
{
    /// <summary>Query text.</summary>
    [BindProperty]
    public string Query { get; set; } = "обращения и заявки поддержки";

    /// <summary>Found documents with the score.</summary>
    public IReadOnlyList<RagSearch.Hit> Hits { get; private set; } = [];

    /// <summary>Terms of the query used for the match.</summary>
    public IReadOnlyList<string> Terms { get; private set; } = [];

    /// <summary>Number of documents in the knowledge base.</summary>
    public int DocumentCount { get; private set; }

    /// <summary>Ran search flag.</summary>
    public bool Searched { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var documents = await BuildDocumentsAsync(cancellationToken);
        DocumentCount = documents.Count;
        Terms = RagSearch.Terms(Query);
        Hits = RagSearch.Search(Query, documents);
        Searched = true;
    }

    /// <summary>Searches the knowledge base.</summary>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var documents = await BuildDocumentsAsync(cancellationToken);
        DocumentCount = documents.Count;
        Terms = RagSearch.Terms(Query);
        Hits = RagSearch.Search(Query, documents);
        Searched = true;
        return Page();
    }

    private async Task<IReadOnlyList<RagSearch.Document>> BuildDocumentsAsync(CancellationToken cancellationToken)
    {
        var documents = new List<RagSearch.Document>();
        var products = await db.Products
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .Select(product => new { product.Name, product.Industry, product.Stack, product.Slug })
            .ToListAsync(cancellationToken);
        documents.AddRange(products.Select(product => new RagSearch.Document(
            product.Name,
            $"{product.Industry} {product.Stack}",
            "решение",
            $"/product/{product.Slug}")));

        var cases = await db.ConfirmedCases
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(20)
            .Select(item => new { item.Title, item.Result, item.Term })
            .ToListAsync(cancellationToken);
        documents.AddRange(cases.Select(item => new RagSearch.Document(
            item.Title,
            $"{item.Result} {item.Term}",
            "кейс",
            "/Test/Cases")));

        var sellers = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .Select(seller => new { seller.Name, seller.Description, seller.Industries, seller.Stack, seller.Slug })
            .ToListAsync(cancellationToken);
        documents.AddRange(sellers.Select(seller => new RagSearch.Document(
            seller.Name,
            $"{seller.Description} {seller.Industries} {seller.Stack}",
            "исполнитель",
            $"/seller/{seller.Slug}")));

        return documents;
    }
}
