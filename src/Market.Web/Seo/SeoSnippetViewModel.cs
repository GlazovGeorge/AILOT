namespace Market.Web.Seo;

/// <summary>Предпросмотр сниппета под полями SEO: итоговые значения и бренд, который допишет макет.</summary>
public sealed record SeoSnippetViewModel(SeoSnippet Snippet, string BrandName)
{
    public bool TitleTooLong => Snippet.Title.Length > SeoFormulas.VisibleTitleLength;

    public bool DescriptionTooLong => Snippet.Description.Length > SeoFormulas.DescriptionLength;
}
