using System.Text.RegularExpressions;

namespace Market.Domain;

/// <summary>
/// Ручное переопределение <c>title</c>, <c>H1</c> и <c>description</c> страницы витрины. Пустое поле
/// означает «взять формулу страницы», заполненное — перекрывает её. Разметка в полях недопустима:
/// они уходят в <c>&lt;head&gt;</c> и заголовок как текст.
/// </summary>
public sealed partial record SeoFields(string Title, string H1, string Description)
{
    public const int MaxTitleLength = 70;
    public const int MaxH1Length = 120;
    public const int MaxDescriptionLength = 200;

    /// <summary>
    /// Ничего не переопределено — везде действуют формулы. Каждый вызов даёт новый экземпляр:
    /// поля — owned-тип EF Core, и один общий объект у двух сущностей в одном контексте ломает
    /// сохранение второй («ProductId is part of a key»). Равенство — по значению, как у записи.
    /// </summary>
    public static SeoFields Empty => new(string.Empty, string.Empty, string.Empty);

    /// <summary>
    /// Собирает поля из пользовательского ввода: теги вырезаются, пробелы схлопываются, затем
    /// проверяется длина. <c>null</c> равен пустой строке.
    /// </summary>
    /// <exception cref="ArgumentException">Поле после очистки длиннее своего предела.</exception>
    public static SeoFields Parse(string? title, string? h1, string? description)
    {
        var cleanTitle = Clean(title);
        var cleanH1 = Clean(h1);
        var cleanDescription = Clean(description);

        if (cleanTitle.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Поле «Title» длиннее {MaxTitleLength} знаков.", nameof(title));
        }

        if (cleanH1.Length > MaxH1Length)
        {
            throw new ArgumentException($"Поле «H1» длиннее {MaxH1Length} знаков.", nameof(h1));
        }

        if (cleanDescription.Length > MaxDescriptionLength)
        {
            throw new ArgumentException($"Поле «Description» длиннее {MaxDescriptionLength} знаков.", nameof(description));
        }

        return new SeoFields(cleanTitle, cleanH1, cleanDescription);
    }

    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var text = TagPattern().Replace(value, " ");
        return WhitespacePattern().Replace(text, " ").Trim();
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
