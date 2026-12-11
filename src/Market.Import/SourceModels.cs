namespace Market.Import;

/// <summary>Карточка товара источника (`GET /api-front/v1/products/&lt;slug&gt;`).</summary>
internal sealed class SourceProduct
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Article { get; set; }
    public string? Description { get; set; }
    public string? Content { get; set; }
    public long Price { get; set; }
    public SourceShop? Shop { get; set; }
    public SourceCategory? Category { get; set; }
    public List<string> Images { get; set; } = [];
    public List<SourceOptionGroup> Options { get; set; } = [];
}

/// <summary>Продавец источника (поле <c>shop</c>).</summary>
internal sealed class SourceShop
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

/// <summary>Категория источника (поле <c>category</c>).</summary>
internal sealed class SourceCategory
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

/// <summary>Группа вариантов (поле <c>options</c>) — у источника «Обычный», «Цвет» и т.п.</summary>
internal sealed class SourceOptionGroup
{
    public string Name { get; set; } = string.Empty;
    public List<SourceOptionItem> Items { get; set; } = [];
}

/// <summary>Один вариант товара внутри группы.</summary>
internal sealed class SourceOptionItem
{
    public long Id { get; set; }
    public string? Slug { get; set; }
    public string? Article { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Name { get; set; }
    public bool IsAvailable { get; set; }
    public long Price { get; set; }
    public int Quantity { get; set; }

    /// <summary>Устойчивый код варианта — slug, затем артикул, затем числовой id источника.</summary>
    public string ResolveCode() =>
        !string.IsNullOrWhiteSpace(Slug) ? Slug
        : !string.IsNullOrWhiteSpace(Article) ? Article
        : Id.ToString();
}
