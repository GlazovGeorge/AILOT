namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Search over the demo knowledge base: the confirmed cases, the solution cards and the executors. The
/// prototype has no vector embeddings and no external AI — the ranking is a transparent term match, so
/// every answer can name its sources.
/// </summary>
public static class RagSearch
{
    /// <summary>Document of the knowledge base.</summary>
    /// <param name="Title">Title of the document.</param>
    /// <param name="Text">Body text used for the match.</param>
    /// <param name="Source">Human label of the source, e.g. «кейс».</param>
    /// <param name="Url">Link to the source on the platform.</param>
    public sealed record Document(string Title, string Text, string Source, string Url);

    /// <summary>Document found by the query with the matched terms and the score.</summary>
    public sealed record Hit(Document Document, int Score, IReadOnlyList<string> Terms);

    private static readonly HashSet<string> StopWords =
    [
        "какой", "какая", "какие", "какое", "кто", "что", "где", "когда", "для", "или", "при", "про",
        "как", "чем", "это", "есть", "нужен", "нужна", "нужно", "можно", "может", "сделать", "делать", "ли", "по", "на", "из", "в",
        "и", "с", "у", "о", "не", "а", "же", "бы", "мы", "вы", "они", "она", "он", "мне", "нам",
    ];

    /// <summary>Searches the documents by the query terms.</summary>
    public static IReadOnlyList<Hit> Search(string query, IReadOnlyList<Document> documents, int limit = 5)
    {
        ArgumentNullException.ThrowIfNull(documents);
        var terms = Terms(query);
        if (terms.Count == 0 || documents.Count == 0)
        {
            return [];
        }

        var hits = new List<Hit>();
        foreach (var document in documents)
        {
            var title = document.Title.ToLowerInvariant();
            var text = document.Text.ToLowerInvariant();
            var matched = new List<string>();
            var score = 0;
            foreach (var term in terms)
            {
                var weight = title.Contains(term, StringComparison.Ordinal) ? 3
                    : text.Contains(term, StringComparison.Ordinal) ? 1
                    : 0;
                if (weight > 0)
                {
                    score += weight;
                    matched.Add(term);
                }
            }

            if (score > 0)
            {
                hits.Add(new Hit(document, score, matched));
            }
        }

        return hits
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => hit.Document.Title)
            .Take(limit)
            .ToList();
    }

    /// <summary>Splits the query into the distinct terms, dropping the punctuation and the stop words.</summary>
    public static IReadOnlyList<string> Terms(string query) => (query ?? string.Empty)
        .ToLowerInvariant()
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select(part => new string(part.Where(char.IsLetter).ToArray()))
        .Where(term => term.Length >= 3 && !StopWords.Contains(term))
        .Distinct()
        .ToList();
}
