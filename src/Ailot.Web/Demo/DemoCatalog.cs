using System.Text.Json;

namespace Ailot.Web.Demo;

/// <summary>Isolated interactive design examples. No real user, payment, or operational data is used.</summary>
public static class DemoCatalog
{
    public sealed record Group(string Id, string Name, string Description, string Icon);
    public static readonly IReadOnlyList<Group> Groups = [
        new("funnel", "Диагностика и внедрение", "От бизнес-задачи до подтверждённого результата", "01"),
        new("buyer", "Кабинет заказчика", "Компания, проблемы, финансы и коммуникации", "02"),
        new("seller", "Кабинет исполнителя", "Профиль, продукты, репутация и экономика", "03"),
        new("junior", "Молодые специалисты", "Биржа микрозадач, наставничество и кейсы", "04"),
        new("operator", "Оператор платформы", "Воронка, контроль пилотов, доверие и развитие", "05"),
        new("services", "Дополнительные сервисы", "Интеграции, партнёры и механики площадки", "06"),
    ];

    public sealed record Metric(string Label, string Value, string? Note = null);
    public sealed record ActionLink(string Label, string? Target = null, string? Success = null);
    public sealed record Card(string Title, string Description, string? Tag = null, string[]? Details = null, ActionLink? Action = null);
    public sealed record Row(string[] Cells, string? Status = null, string? Target = null);
    public sealed record Table(string Title, string[] Columns, Row[] Rows);
    public sealed record Field(string Label, string Value, string? Type = null, string[]? Options = null);
    public sealed record Form(string Title, string Description, Field[] Fields, string Submit, string Success);
    public sealed record Step(string Title, string Description, string Status);
    public sealed record Bar(string Label, string Value, int Percent);
    public sealed record Message(string Sender, string Text, string Time, bool Own = false);
    public sealed record Screen
    {
        public string Slug { get; init; } = "";
        public string Group { get; init; } = "";
        public string Title { get; init; } = "";
        public string Lead { get; init; } = "";
        public string Kind { get; init; } = "detail";
        public string? Context { get; init; }
        public string? CardsTitle { get; init; }
        public string? ChartTitle { get; init; }
        public string? TimelineTitle { get; init; }
        public string? Note { get; init; }
        public Metric[] Metrics { get; init; } = [];
        public Card[] Cards { get; init; } = [];
        public Table? Table { get; init; }
        public Form? Form { get; init; }
        public Step[] Timeline { get; init; } = [];
        public Bar[] Chart { get; init; } = [];
        public Message[] Messages { get; init; } = [];
        public ActionLink[] Actions { get; init; } = [];
    }

    public static readonly IReadOnlyList<Screen> Screens = Load();
    public static Screen? Find(string? slug) => Screens.FirstOrDefault(screen => screen.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
    public static Group? FindGroup(string? id) => Groups.FirstOrDefault(group => group.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    public static string Url(string? target) => target is null ? "/demo" : target.StartsWith('/') ? target : "/demo/" + target;

    private static IReadOnlyList<Screen> Load()
    {
        using var stream = typeof(DemoCatalog).Assembly.GetManifestResourceStream("Ailot.Web.Demo.demo-screens.json")
            ?? throw new InvalidOperationException("Missing demo screen catalog.");
        return JsonSerializer.Deserialize<Screen[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("Invalid demo screen catalog.");
    }
}
