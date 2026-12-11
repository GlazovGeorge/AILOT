namespace Market.Domain;

/// <summary>Информационная страница консоли (/page/&lt;slug&gt; на витрине).</summary>
public sealed class InfoPage
{
    private InfoPage()
    {
    }

    /// <summary>Создаёт страницу. Новая страница активна сразу.</summary>
    /// <exception cref="ArgumentException">Заголовок пустой.</exception>
    public InfoPage(Slug slug, string title, string content)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Заголовок страницы не может быть пустым.", nameof(title));
        }

        Slug = slug ?? throw new ArgumentNullException(nameof(slug));
        Title = title;
        Content = content;
        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>URL-адрес страницы.</summary>
    public Slug Slug { get; private set; } = null!;

    /// <summary>Заголовок.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Содержимое страницы.</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>Показывается ли страница на витрине.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Момент последнего изменения.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Ручные SEO-поля страницы; пустые — заголовок и первые знаки текста.</summary>
    public SeoFields Seo { get; private set; } = SeoFields.Empty;

    /// <summary>Заменяет SEO-поля целиком.</summary>
    public void SetSeo(SeoFields seo)
    {
        Seo = seo ?? throw new ArgumentNullException(nameof(seo));
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Обновляет заголовок и содержимое.</summary>
    /// <exception cref="ArgumentException">Заголовок пустой.</exception>
    public void UpdateContent(string title, string content)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Заголовок страницы не может быть пустым.", nameof(title));
        }

        Title = title;
        Content = content;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Меняет адрес страницы. Отдельно от <see cref="UpdateContent"/> — смена адреса ломает
    /// существующие ссылки, вызывающая сторона должна предупредить об этом.
    /// </summary>
    public void ChangeSlug(Slug slug)
    {
        Slug = slug ?? throw new ArgumentNullException(nameof(slug));
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Показывает страницу на витрине.</summary>
    public void Activate()
    {
        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Скрывает страницу с витрины.</summary>
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
