using System.Text.Json;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Web.Catalog;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages;

/// <summary>
/// Landing page and the AI-analyst funnel: screen 1 offers the route, screen 2 takes the site or the task,
/// screen 3 shows the analysis progress, screen 4 confirms the understanding and screen 5 offers the
/// solution cards. The analyst uses the optional external model or a heuristic based on the visitor's input.
/// </summary>
[EnableRateLimiting("dynamic")]
public sealed class IndexModel(AilotDbContext db, IAiChatClient chatClient, ICatalogQueries catalogQueries) : PageModel
{
    /// <summary>Categories of the catalog menu.</summary>
    public IReadOnlyList<Category> Categories { get; private set; } = [];
    public Category? SelectedCategory { get; private set; }
    public Paged<Product> Products { get; private set; } = new([], 1, 1);
    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = new Dictionary<int, PriceQuote>();
    public string CatalogUrl => SelectedCategory is null ? "/catalog" : "/category/" + SelectedCategory.Slug.Value;

    /// <summary>Number of the implemented solutions: the published confirmed cases.</summary>
    public int ImplementedSolutions { get; private set; }

    /// <summary>Number of the verified executors.</summary>
    public int AttestedExecutors { get; private set; }

    /// <summary>Number of the active solution cards, the search placeholder hint.</summary>
    public int ProductCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? category, CancellationToken cancellationToken)
    {
        Categories = await catalogQueries.GetCategoriesAsync(cancellationToken);
        if (!string.IsNullOrEmpty(category))
        {
            SelectedCategory = Categories.FirstOrDefault(item => string.Equals(item.Slug.Value, category, StringComparison.OrdinalIgnoreCase));
            if (SelectedCategory is null) return NotFound();
        }
        // The homepage is a compact preview; the full catalog handles paging and advanced filters.
        var listing = await catalogQueries.QueryAsync(new CatalogQuery(CategoryId: SelectedCategory?.Id, Sort: CatalogSort.Newest), 1, cancellationToken);
        Products = new Paged<Product>(listing.Items.Take(12).ToList(), 1, 1);
        Prices = await StorefrontPrices.QuoteAsync(catalogQueries, Products.Items, cancellationToken);
        ImplementedSolutions = await db.ConfirmedCases.CountAsync(cancellationToken);
        var verifiedSellerIds = await db.ExecutorVerifications
            .Where(verification => verification.Status == ExecutorVerificationStatus.Verified)
            .Select(verification => verification.SellerId)
            .Distinct()
            .ToListAsync(cancellationToken);
        AttestedExecutors = await db.Sellers.CountAsync(
            seller => seller.VerifiedAtUtc != null || verifiedSellerIds.Contains(seller.Id),
            cancellationToken);
        ProductCount = await db.Products.CountAsync(product => product.IsActive && !product.HiddenByOwner && product.Seller.State == SellerState.Active, cancellationToken);
        return Page();
    }

    /// <summary>Generate a per-browser token on demand, never in the cached storefront HTML.</summary>
    public IActionResult OnGetAnalystToken([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Headers.CacheControl = "no-store";
        return new JsonResult(new
        {
            requestToken = tokens.RequestToken,
            owner = User.IsInRole(Ailot.Infrastructure.Identity.IdentityRoles.Owner),
        });
    }

    /// <summary>Analysis request of the funnel.</summary>
    public sealed class AnalyzeRequest
    {
        /// <summary>Link to the site of the visitor, optional.</summary>
        public string? Site { get; set; }

        /// <summary>Problem or task described by the visitor, optional.</summary>
        public string? Text { get; set; }

        /// <summary>Clarification added on screen 4, optional.</summary>
        public string? Clarification { get; set; }
    }

    /// <summary>
    /// Builds preliminary hypotheses, clarifying questions and solution cards from the visible catalog.
    /// </summary>
    public async Task<IActionResult> OnPostAnalyzeAsync(
        [FromBody] AnalyzeRequest? request,
        CancellationToken cancellationToken)
    {
        request ??= new AnalyzeRequest();
        var site = (request.Site ?? string.Empty).Trim();
        var text = (request.Text ?? string.Empty).Trim();
        var clarification = (request.Clarification ?? string.Empty).Trim();
        if (clarification.Length == 0 && site.Length == 0 && text.Length == 0)
        {
            return new JsonResult(new { error = "Опишите задачу или укажите ссылку на сайт." }) { StatusCode = 400 };
        }

        if (site.Length > 500 || text.Length > 4000 || clarification.Length > 4000)
        {
            return new JsonResult(new { error = "Слишком длинный ввод: компания — до 500 символов, задача и уточнение — до 4000." }) { StatusCode = 400 };
        }

        var products = await db.Products
            .Where(product => product.IsActive && !product.HiddenByOwner && product.Seller.State == SellerState.Active)
            .OrderBy(product => product.Id)
            .Select(product => new CatalogItem(
                product.Id,
                product.Name,
                product.ShortDescription,
                product.Industry,
                product.Stack,
                product.PriceKopecks,
                product.Slug.Value,
                product.Seller.Name,
                product.Category.Name))
            .ToListAsync(cancellationToken);

        var corpus = string.Join(' ', new[] { site, text, clarification }).ToLowerInvariant();
        var tokens = Tokenize(corpus).ToList();
        var themes = DetectThemes(corpus).Take(3).ToList();
        var industryGuess = DetectIndustry(corpus, products.Select(product => product.Industry));

        var problems = themes
            .Take(3)
            .Select(theme => new ProblemCard(theme.Title, theme.Description, theme.Question))
            .ToList();

        var scored = products
            .Select(product =>
            {
                var haystack = (product.Name + " " + product.ShortDescription + " " + product.Industry + " " + product.Stack + " " + product.CategoryName).ToLowerInvariant();
                var themeMatches = themes
                    .Select((theme, index) => new
                    {
                        Index = index,
                        Matches = theme.Keywords.Count(keyword => haystack.Contains(keyword, StringComparison.Ordinal)),
                    })
                    .OrderByDescending(item => item.Matches)
                    .First();
                return new
                {
                    Product = product,
                    ThemeIndex = themeMatches.Matches > 0 ? themeMatches.Index : -1,
                    Score = Score(haystack, tokens) + themeMatches.Matches * 2
                        + (industryGuess is not null && product.Industry == industryGuess && themeMatches.Matches > 0 ? 3 : 0),
                };
            })
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Product.Id)
            .ToList();
        // Keep the model context bounded, but present the best-scoring candidates before arbitrary IDs.
        var aiCatalog = scored.Take(30).Select(item => item.Product).ToList();
        scored = scored.Where(item => item.Score > 0).Take(3).ToList();

        var solutionCards = scored.Select(item => new SolutionCard(
            item.Product.Name,
            item.Product.SellerName,
            string.IsNullOrWhiteSpace(item.Product.Industry) ? item.Product.CategoryName : item.Product.Industry,
            item.Product.PriceKopecks,
            (item.Product.PriceKopecks / 100m).ToString("N0") + " ₽",
            "/product/" + item.Product.Slug,
            problems.Count == 0 || item.ThemeIndex < 0 ? string.Empty : problems[item.ThemeIndex].Title)).ToList();

        var sourceLabel = site.Length > 0 ? "введённые данные о компании: " + site : "ваше описание задачи";
        var sourcePhrase = site.Length > 0 ? "По введённым вами данным о компании" : "По вашему описанию задачи";

        // The external model is optional: when the gateway is configured and answers valid JSON, its
        // report replaces the heuristic one. Any failure falls back to the catalog heuristic silently —
        // the visitor still gets an analysis, and the demo note says which path produced it.
        var aiResponse = await TryAnalyzeWithAiAsync(
            site, text, clarification, sourceLabel, aiCatalog, cancellationToken);
        if (aiResponse is not null)
        {
            return new JsonResult(aiResponse);
        }

        var mainTheme = themes[0];
        var understanding = string.IsNullOrWhiteSpace(clarification)
            ? $"Вижу задачу в направлении «{mainTheme.Title.ToLowerInvariant()}». {sourcePhrase} я собрал(а) гипотезы и подобрал(а) решения каталога, которые закрывают эту задачу."
            : $"Спасибо за уточнение. Пересобрал(а) анализ: {mainTheme.Title.ToLowerInvariant()} — основная задача. Учёл(ла) ваши правки: «{Truncate(clarification, 140)}».";

        return new JsonResult(new AnalysisResponse(
            sourceLabel,
            understanding,
            mainTheme.Question,
            industryGuess ?? "универсальные задачи",
            problems,
            solutionCards,
            "ИИ-аналитик работает в демонстрационном режиме: внешняя модель недоступна, отчёт собран из вашего описания и каталога площадки."));
    }

    /// <summary>
    /// Asks the configured model gateway for the short report: understanding, clarifying question,
    /// problems and the names of catalog solutions. Returns <c>null</c> on any failure so the caller
    /// keeps the heuristic report.
    /// </summary>
    private async Task<AnalysisResponse?> TryAnalyzeWithAiAsync(
        string site,
        string text,
        string clarification,
        string sourceLabel,
        IReadOnlyList<CatalogItem> products,
        CancellationToken cancellationToken)
    {
        if (!chatClient.IsConfigured)
        {
            return null;
        }

        try
        {
            var catalog = string.Join(
                '\n',
                products.Select(item => $"- {item.Name} — {Truncate(item.ShortDescription, 500)} ({item.Industry})"));
            const string systemPrompt = """
                Ты — ИИ-аналитик площадки AILOT. Анализируешь задачу бизнеса и предлагаешь решения из каталога.
                Отвечай только одним JSON-объектом без markdown и без текста вокруг него, строго такого вида:
                {"understanding":"2-3 предложения, что ты понял о задаче","clarifyQuestion":"один уточняющий вопрос с вариантом подтверждения","industry":"отрасль или 'универсальные задачи'","problems":[{"title":"короткое название проблемы","description":"1-2 предложения: что происходит и почему это больно","question":"уточняющий вопрос именно по этой проблеме"}],"solutionNames":["точное название решения из каталога"]}
                В problems дай 2-3 гипотезы и в каждой заполни все три поля: title, description, question. В solutionNames выбери до 3 релевантных решений ТОЛЬКО из списка каталога, точно как они названы. Если подходящих нет, оставь список пустым.
                Пиши по-русски, кратко, без выдуманных цифр и без обещаний результата. Ты не посещал сайт компании: не утверждай, что проверил его или обнаружил подтверждённые факты.
                """;
            var userPrompt = $"""
                Сайт: {(site.Length == 0 ? "не указан" : site)}
                Описание задачи: {(text.Length == 0 ? "не указано" : text)}
                Уточнение от пользователя: {(clarification.Length == 0 ? "нет" : clarification)}

                Каталог решений (название — краткое описание (отрасль)):
                {catalog}
                """;
            var rawAnswer = await chatClient.CompleteAsync(systemPrompt, userPrompt, 1200, cancellationToken);
            var json = ExtractJsonObject(rawAnswer);
            if (json is null)
            {
                return null;
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var understanding = ReadString(root, "understanding");
            if (string.IsNullOrWhiteSpace(understanding))
            {
                return null;
            }

            var problems = new List<ProblemCard>();
            if (root.TryGetProperty("problems", out var problemsElement) && problemsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var problemElement in problemsElement.EnumerateArray())
                {
                    var title = ReadString(problemElement, "title");
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        continue;
                    }

                    var question = ReadString(problemElement, "question");
                    if (string.IsNullOrWhiteSpace(question))
                    {
                        question = "Правильно ли я понял(а), что проблема в этом: " + title.ToLowerInvariant() + "?";
                    }

                    problems.Add(new ProblemCard(
                        title,
                        ReadString(problemElement, "description"),
                        question));
                }
            }

            if (problems.Count == 0)
            {
                return null;
            }

            var pickedNames = new List<string>();
            if (root.TryGetProperty("solutionNames", out var namesElement) && namesElement.ValueKind == JsonValueKind.Array)
            {
                pickedNames.AddRange(namesElement.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => item.GetString() ?? string.Empty)
                    .Where(name => name.Length > 0));
            }

            var picked = new List<SolutionCard>();
            foreach (var candidate in pickedNames)
            {
                if (picked.Count >= 3)
                {
                    break;
                }

                var product = products.FirstOrDefault(item =>
                    item.Name.Equals(candidate.Trim(), StringComparison.OrdinalIgnoreCase));
                if (product is null || picked.Any(card => card.Name == product.Name))
                {
                    continue;
                }

                picked.Add(new SolutionCard(
                    product.Name,
                    product.SellerName,
                    string.IsNullOrWhiteSpace(product.Industry) ? product.CategoryName : product.Industry,
                    product.PriceKopecks,
                    (product.PriceKopecks / 100m).ToString("N0") + " ₽",
                    "/product/" + product.Slug,
                    string.Empty));
            }

            var clarifyQuestion = ReadString(root, "clarifyQuestion");
            if (string.IsNullOrWhiteSpace(clarifyQuestion))
            {
                clarifyQuestion = problems[0].Question;
            }

            return new AnalysisResponse(
                sourceLabel,
                understanding.Trim(),
                clarifyQuestion,
                string.IsNullOrWhiteSpace(ReadString(root, "industry")) ? "универсальные задачи" : ReadString(root, "industry"),
                problems.Take(3).ToList(),
                picked,
                "Отчёт собран внешней моделью через AI-шлюз площадки; карточки решений — из каталога AILOT.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // The gateway is optional: a timeout, an error or unparsable JSON keeps the heuristic report.
            return null;
        }
    }

    private static string ReadString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static string? ExtractJsonObject(string raw)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        return start >= 0 && end > start ? raw[start..(end + 1)] : null;
    }

    private sealed record CatalogItem(
        int Id,
        string Name,
        string ShortDescription,
        string Industry,
        string Stack,
        long PriceKopecks,
        string Slug,
        string SellerName,
        string CategoryName);

    public sealed record ProblemCard(string Title, string Description, string Question);

    public sealed record SolutionCard(string Name, string Seller, string Industry, long Price, string PriceLabel, string Url, string ProblemTitle);

    public sealed record AnalysisResponse(
        string Source,
        string Understanding,
        string ClarifyQuestion,
        string Industry,
        IReadOnlyList<ProblemCard> Problems,
        IReadOnlyList<SolutionCard> Solutions,
        string DemoNote);

    /// <summary>«N товаров» по правилам русского языка — подпись плитки категории и каталога.</summary>
    public static string CountLabel(int count) => Plural(count, "товар", "товара", "товаров");

    /// <summary>«N продавцов» — подпись иснолнителей.</summary>
    public static string SellersLabel(int count) => Plural(count, "продавец", "продавца", "продавцов");

    private static string Plural(int count, string one, string few, string many)
    {
        var lastTwo = count % 100;
        var last = count % 10;
        if (lastTwo is >= 11 and <= 19)
        {
            return $"{count} {many}";
        }

        return last switch
        {
            1 => $"{count} {one}",
            2 or 3 or 4 => $"{count} {few}",
            _ => $"{count} {many}",
        };
    }
    private static IEnumerable<string> Tokenize(string text) => text
        .ToLowerInvariant()
        .Split([' ', '\n', '\r', ',', '.', ';', ':', '!', '?', '«', '»', '"', '\'', '(', ')', '/', '\\', '—', '-', '+'], StringSplitOptions.RemoveEmptyEntries)
        .Where(token => token.Length >= 4)
        .Distinct();

    private static int Score(string haystack, IEnumerable<string> tokens)
    {
        var lower = haystack.ToLowerInvariant();
        return tokens.Count(token => lower.Contains(token, StringComparison.Ordinal));
    }

    private static IReadOnlyList<Theme> DetectThemes(string corpus)
    {
        var themes = new List<Theme>();
        void Add(string[] keywords, string title, string description, string question)
        {
            if (keywords.Any(keyword => corpus.Contains(keyword, StringComparison.Ordinal)))
            {
                themes.Add(new Theme(title, description, question, keywords));
            }
        }

        Add(
            ["ответ", "поддержк", "обращен", "заявк", "тикет", "чат"],
            "Долгая обработка обращений клиентов",
            "Входящие сообщения обрабатываются вручную: ответ занимает часы, часть обращений теряется в каналах.",
            "Правильно ли я понял(а), что главная боль — медленный первый ответ клиенту и ручной разбор обращений?");
        Add(
            ["продаж", "конверс", "лид", "маркетп", "клиент", "выручк"],
            "Потеря лидов и низкая конверсия",
            "Лиды приходят из разных каналов, квалификация ручная, время на ответ влияет на конверсию в сделку.",
            "Верно ли, что важно не потерять входящие лиды и ускорить квалификацию?");
        Add(
            ["брак", "качеств", "контрол", "производ", "лини", "дефект"],
            "Ручной контроль качества",
            "Проверка качества выполняется выборочно и глазами: часть брака доходит до клиента, отчёты собираются вручную.",
            "Правильно ли я понял(а), что задача — контролировать качество на линии без ручной проверки?");
        Add(
            ["документ", "отчет", "отчёт", "бухгал", "закрыт", "excel", "таблиц"],
            "Ручная отчётность и документы",
            "Данные для отчётов собираются из разных источников вручную, закрытие периода затягивается.",
            "Верно ли, что основная задача — автоматизировать отчёты и сбор данных?");
        Add(
            ["найм", "кандидат", "hr", "отбор", "персонал", "обучен"],
            "Долгий отбор и адаптация сотрудников",
            "Резюме и отклики просматриваются вручную, время до шортлиста занимает дни, адаптация не системная.",
            "Правильно ли я понял(а), что задача — ускорить отбор кандидатов и адаптацию?");
        Add(
            ["ит", "безопасн", "интеграц", "crm", "1с", "систем", "данн"],
            "Разрозненные системы и данные",
            "Данные живут в разных системах, интеграции нет, аналитика строится вручную поверх выгрузок.",
            "Верно ли, что основная задача — связать системы и навести порядок в данных?");

        if (themes.Count == 0)
        {
            themes.Add(new Theme(
                "Ручные операции в ключевых процессах",
                "Команда тратит время на операции, которые можно автоматизировать: ввод данных, маршрутизация, подготовка ответов.",
                "Правильно ли я понял(а), что задача — убрать ручные операции из ключевого процесса?",
                ["ассистент", "автоматизац", "бот", "оптимизац", "процесс"]));
            themes.Add(new Theme(
                "Разрозненные данные и ручная аналитика",
                "Для отчётов данные собираются из разных систем вручную, единого источника правды нет.",
                "Нужно ли навести порядок в данных и отчётности?",
                ["данн", "аналитик", "дашборд", "отчет", "отчёт", "метрик"]));
        }

        return themes;
    }

    private static string? DetectIndustry(string corpus, IEnumerable<string> industries) => industries
        .Where(industry => !string.IsNullOrWhiteSpace(industry))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .FirstOrDefault(industry => corpus.Contains(industry.ToLowerInvariant(), StringComparison.Ordinal))
        ?? (corpus.Contains("ритейл", StringComparison.Ordinal) || corpus.Contains("магазин", StringComparison.Ordinal)
            ? "Ритейл и e-commerce"
            : corpus.Contains("производ", StringComparison.Ordinal) || corpus.Contains("логист", StringComparison.Ordinal)
                ? "Производство и логистика"
                : corpus.Contains("банк", StringComparison.Ordinal) || corpus.Contains("финанс", StringComparison.Ordinal)
                    ? "Финансы и банки"
                    : corpus.Contains("hr", StringComparison.Ordinal) || corpus.Contains("найм", StringComparison.Ordinal)
                        ? "HR и обучение"
                        : null);

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length] + "…";

    private sealed record Theme(string Title, string Description, string Question, IReadOnlyList<string> Keywords);
}
