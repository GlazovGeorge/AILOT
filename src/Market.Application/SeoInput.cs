namespace Market.Application;

/// <summary>Поля формы SEO — как пришли из формы, до очистки и проверки длины (см. <c>SeoFields.Parse</c>).</summary>
public sealed record SeoInput(string? Title, string? H1, string? Description);
