using System.Globalization;
using System.Text;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Assistant of the decision maker: answers the question about the platform with a short answer and the
/// links to the sources. The prototype has no external AI — the intents are recognised by keywords and the
/// answer is composed from the demo data, honestly marked as a catalogue summary.
/// </summary>
public static class LprAssistant
{
    /// <summary>Executor of the demo marketplace.</summary>
    public sealed record SellerFact(
        string Name,
        string Industries,
        string Stack,
        int ConfirmedCases,
        int Products,
        bool Verified,
        bool Pro,
        string Url);

    /// <summary>Confirmed case of the demo marketplace.</summary>
    public sealed record CaseFact(string Title, string Result, string Term, string ExecutorName, string Url);

    /// <summary>Solution card of the demo marketplace.</summary>
    public sealed record ProductFact(string Name, string SellerName, long PriceKopecks, string Industry, string Url);

    /// <summary>Snapshot of the demo data the answer is composed from.</summary>
    public sealed record Snapshot(
        IReadOnlyList<SellerFact> Sellers,
        IReadOnlyList<CaseFact> Cases,
        IReadOnlyList<ProductFact> Products,
        long MedianPriceKopecks);

    /// <summary>Answer of the assistant with the recognised intent and the sources.</summary>
    public sealed record Answer(string Text, IReadOnlyList<RagSearch.Document> Sources, string Intent);

    /// <summary>Answers the question by the snapshot of the demo data.</summary>
    public static Answer AnswerQuestion(string question, Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var text = (question ?? string.Empty).Trim().ToLowerInvariant();
        if (text.Length == 0)
        {
            return new Answer(
                "Спросите про исполнителей, подтверждённые кейсы, цены решений или соответствие требованиям — ответ будет со ссылками на источники.",
                [],
                "empty");
        }

        if (HasAny(text, "кто", "исполнител", "подрядчик", "команд", "компани"))
        {
            return SellersAnswer(snapshot);
        }

        if (HasAny(text, "кейс", "пример", "результат", "опыт", "подтвержд"))
        {
            return CasesAnswer(snapshot);
        }

        if (HasAny(text, "сколько", "цена", "стоит", "бюджет", "руб", "дорог"))
        {
            return PriceAnswer(snapshot);
        }

        if (HasAny(text, "безопасн", "152", "персональн", "соответств", "compliance", "регулятор"))
        {
            return new Answer(
                "В карточках решений есть блок Compliance: требования 152-ФЗ и отраслевых регуляторов с отметками «соответствует», «частично» или «не соответствует». Отметки ставит оператор площадки, они не заменяют юридический аудит. Например, у решений в производстве проверяется промышленная безопасность автоматизации, в финансах — банковская тайна.",
                snapshot.Products.Take(3).Select(product => Document(product)).ToList(),
                "compliance");
        }

        return SummaryAnswer(snapshot);
    }

    private static Answer SellersAnswer(Snapshot snapshot)
    {
        var sellers = snapshot.Sellers
            .OrderByDescending(seller => seller.Verified)
            .ThenByDescending(seller => seller.ConfirmedCases)
            .Take(3)
            .ToList();
        if (sellers.Count == 0)
        {
            return new Answer("В демо-базе пока нет исполнителей.", [], "sellers");
        }

        var builder = new StringBuilder("Кандидаты в подбор: ");
        builder.Append(string.Join("; ", sellers.Select(seller =>
            $"{seller.Name} — подтверждённых кейсов {seller.ConfirmedCases}, решений {seller.Products}" +
            (seller.Verified ? ", компания проверена" : ", проверка не пройдена") +
            (seller.Pro ? ", тариф Pro" : string.Empty) +
            $", отрасли: {seller.Industries}")));
        builder.Append('.');
        return new Answer(
            builder.ToString(),
            sellers.Select(seller => new RagSearch.Document(
                seller.Name,
                seller.Industries + " " + seller.Stack,
                "исполнитель",
                seller.Url)).ToList(),
            "sellers");
    }

    private static Answer CasesAnswer(Snapshot snapshot)
    {
        var cases = snapshot.Cases.Take(4).ToList();
        if (cases.Count == 0)
        {
            return new Answer("Подтверждённых кейсов пока нет.", [], "cases");
        }

        var builder = new StringBuilder("Подтверждённые кейсы: ");
        builder.Append(string.Join("; ", cases.Select(item =>
            $"{item.Title} — {item.Result}, срок {item.Term}, исполнитель {item.ExecutorName}")));
        builder.Append('.');
        return new Answer(
            builder.ToString(),
            cases.Select(item => new RagSearch.Document(
                item.Title,
                item.Result + " " + item.Term,
                "кейс",
                item.Url)).ToList(),
            "cases");
    }

    private static Answer PriceAnswer(Snapshot snapshot)
    {
        if (snapshot.Products.Count == 0)
        {
            return new Answer("В каталоге пока нет решений с ценой.", [], "price");
        }

        var prices = snapshot.Products.Select(product => product.PriceKopecks).OrderBy(price => price).ToList();
        var min = prices[0];
        var max = prices[^1];
        var cheapest = snapshot.Products.OrderBy(product => product.PriceKopecks).Take(3).ToList();
        var text = $"Медиана цены решения — {Rub(snapshot.MedianPriceKopecks)}; вилка каталога — от {Rub(min)} до {Rub(max)}. " +
            "Это цены решений, а не смета задачи: бюджет и срок по брифу считает оценка площадки, вилку подтверждает пилот.";
        return new Answer(
            text,
            cheapest.Select(product => Document(product)).ToList(),
            "price");
    }

    private static Answer SummaryAnswer(Snapshot snapshot)
    {
        var text = $"В демо-каталоге {snapshot.Sellers.Count} исполнителя, {snapshot.Products.Count} решений и {snapshot.Cases.Count} подтверждённых кейсов; медиана цены решения — {Rub(snapshot.MedianPriceKopecks)}. " +
            "Спросите про исполнителей, кейсы, цены или compliance-требования — ассистент ответит по данным площадки со ссылками.";
        return new Answer(
            text,
            snapshot.Cases.Take(2).Select(item => new RagSearch.Document(item.Title, item.Result, "кейс", item.Url))
                .Concat(snapshot.Products.Take(1).Select(Document))
                .ToList(),
            "summary");
    }

    private static RagSearch.Document Document(ProductFact product) => new(
        product.Name,
        $"{product.SellerName} {product.Industry}",
        "решение",
        product.Url);

    private static bool HasAny(string text, params string[] words) =>
        words.Any(word => text.Contains(word, StringComparison.Ordinal));

    private static string Rub(long kopecks) => (kopecks / 100).ToString("N0", CultureInfo.InvariantCulture) + " ₽";
}
