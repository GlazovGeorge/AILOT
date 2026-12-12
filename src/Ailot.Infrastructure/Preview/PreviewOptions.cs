namespace Ailot.Infrastructure.Preview;

/// <summary>
/// Settings of the site preview, configuration section <c>Preview</c>. The template is a setting: the
/// owner may change the preview provider without a rebuild. A template without the <c>{url}</c>
/// placeholder is a misconfiguration and is reported at startup; an empty template means "no preview".
/// </summary>
public sealed class PreviewOptions
{
    /// <summary>Preview address template; <c>{url}</c> is replaced by the encoded site address.</summary>
    public string Template { get; set; } = "https://image.thum.io/get/width/400/crop/250/{url}";
}
