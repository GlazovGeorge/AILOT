using Ailot.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Preview;

/// <summary>
/// Builds the address of the site preview image from a configured template: the site address is encoded
/// and substituted into <c>{url}</c>. Only http and https sites are previewed; an empty template means
/// the product works without a preview, and a template without the placeholder is a misconfiguration
/// reported in the log and at startup, never a silent wrong image.
/// </summary>
internal sealed class TemplatePreview(IOptions<PreviewOptions> options, ILogger<TemplatePreview> logger) : ISitePreview
{
    /// <inheritdoc />
    public Uri? BuildPreviewUri(Uri siteUri)
    {
        if (siteUri.Scheme != Uri.UriSchemeHttp && siteUri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        var template = options.Value.Template;
        if (string.IsNullOrWhiteSpace(template))
        {
            return null;
        }

        if (!template.Contains("{url}", StringComparison.Ordinal))
        {
            logger.LogWarning("Preview template has no placeholder; the preview is not built.");
            return null;
        }

        var address = template.Replace(
            "{url}", Uri.EscapeDataString(siteUri.ToString()), StringComparison.Ordinal);

        if (!Uri.TryCreate(address, UriKind.Absolute, out var previewUri) ||
            (previewUri.Scheme != Uri.UriSchemeHttp && previewUri.Scheme != Uri.UriSchemeHttps))
        {
            logger.LogWarning("Preview template does not produce a valid http address; the preview is not built.");
            return null;
        }

        return previewUri;
    }
}
