using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages;

/// <summary>
/// Landing page and the AI-analyst funnel: screen 1 offers the route, screen 2 takes the site or the task,
/// screen 3 shows the analysis progress, screen 4 confirms the understanding and screen 5 offers the
/// solution cards. The external AI model is not connected: the analyst composes the demo report from the
/// visitor wording and the catalog, and says so.
/// </summary>
[EnableRateLimiting("dynamic")]
public sealed class IndexModel(AilotDbContext db) : PageModel
{
    /// <summary>Categories of the catalog menu.</summary>
    public IReadOnlyList<CategoryLink> Categories { get; private set; } = [];

    /// <summary>Number of the implemented solutions: the published confirmed cases.</summary>
    public int ImplementedSolutions { get; private set; }

    /// <summary>Number of the verified executors.</summary>
    public int AttestedExecutors { get; private set; }

    /// <summary>Number of the active solution cards, the search placeholder hint.</summary>
    public int ProductCount { get; private set; }

    /// <summary>Link of the home catalog menu.</summary>
    public sealed record CategoryLink(string Name, string Slug);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Categories = await db.Categories
            .Where(category => category.IsActive)
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name)
            .Select(category => new CategoryLink(category.Name, category.Slug.Value))
            .ToListAsync(cancellationToken);
        ImplementedSolutions = await db.ConfirmedCases.CountAsync(cancellationToken);
        var verifiedSellerIds = await db.ExecutorVerifications
            .Where(verification => verification.Status == ExecutorVerificationStatus.Verified)
            .Select(verification => verification.SellerId)
            .Distinct()
            .ToListAsync(cancellationToken);
        AttestedExecutors = await db.Sellers.CountAsync(
            seller => seller.VerifiedAtUtc != null || verifiedSellerIds.Contains(seller.Id),
            cancellationToken);
        ProductCount = await db.Products.CountAsync(product => product.IsActive, cancellationToken);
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
    /// Builds the demo analysis: the understanding, the clarifying questions and the solution cards from the
    /// catalog. Heuristic and honest: the external model is not connected.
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

        var products = await db.Products
            .Where(product => product.IsActive)
            .OrderBy(product => product.Id)
            .Select(product => new
            {
                product.Id,
                product.Name,
                product.ShortDescription,
                product.Industry,
                product.Stack,
                product.PriceKopecks,
                Slug = product.Slug.Value,
                SellerName = product.Seller.Name,
                CategoryName = product.Category.Name,
            })
            .ToListAsync(cancellationToken);

        var corpus = string.Join(' ', new[] { site, text, clarification }).ToLowerInvariant();
        var tokens = Tokenize(corpus).ToList();
        var themes = DetectThemes(corpus);
        var industryGuess = DetectIndustry(corpus, products.Select(product => product.Industry));

        var problems = themes
            .Take(3)
            .Select(theme => new
            {
                title = theme.Title,
                description = theme.Description,
                question = theme.Question,
            })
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
                    ThemeIndex = themeMatches.Matches > 0 ? themeMatches.Index : 0,
                    Score = Score(haystack, tokens) + themeMatches.Matches * 2
                        + (industryGuess is not null && product.Industry == industryGuess ? 3 : 0),
                };
            })
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Product.Id)
            .ToList();
        var picked = scored.Where(item => item.Score > 0).Take(4).ToList();
        foreach (var candidate in scored)
        {
            if (picked.Count >= 4)
            {
                break;
            }

            if (!picked.Contains(candidate))
            {
                picked.Add(candidate);
            }
        }

        scored = picked;

        var solutionCards = scored.Select(item => new
        {
            name = item.Product.Name,
            seller = item.Product.SellerName,
            industry = string.IsNullOrWhiteSpace(item.Product.Industry) ? item.Product.CategoryName : item.Product.Industry,
            price = item.Product.PriceKopecks,
            priceLabel = (item.Product.PriceKopecks / 100m).ToString("N0") + " ₽",
            url = "/product/" + item.Product.Slug,
            problemTitle = problems.Count == 0 ? string.Empty : problems[Math.Min(item.ThemeIndex, problems.Count - 1)].title,
        }).ToList();

        var sourceLabel = site.Length > 0 ? "сайт " + ShortHost(site) : "ваше описание задачи";
        var sourcePhrase = site.Length > 0 ? "По данным сайта " + ShortHost(site) : "По вашему описанию задачи";
        var mainTheme = themes[0];
        var understanding = string.IsNullOrWhiteSpace(clarification)
            ? $"Вижу задачу в направлении «{mainTheme.Title.ToLowerInvariant()}». {sourcePhrase} я собрал(а) гипотезы и подобрал(а) решения каталога, которые закрывают эту задачу."
            : $"Спасибо за уточнение. Пересобрал(а) анализ: {mainTheme.Title.ToLowerInvariant()} — основная задача. Учёл(ла) ваши правки: «{Truncate(clarification, 140)}».";

        return new JsonResult(new
        {
            source = sourceLabel,
            understanding,
            clarifyQuestion = mainTheme.Question,
            industry = industryGuess ?? "универсальные задачи",
            problems,
            solutions = solutionCards,
            demoNote = "ИИ-аналитик работает в демонстрационном режиме: внешняя модель не подключена, отчёт собирается из вашего описания и каталога площадки.",
        });
    }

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

    private static string ShortHost(string site)
    {
        var value = site.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return uri.Host;
        }

        value = value.Replace("https://", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("http://", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim('/');
        return value.Split('/')[0];
    }

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length] + "…";

    private sealed record Theme(string Title, string Description, string Question, IReadOnlyList<string> Keywords);
}
