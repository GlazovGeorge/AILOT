namespace Ailot.Application;

/// <summary>Builds the address of the site preview image shown on the confirmation screen.</summary>
public interface ISitePreview
{
    /// <summary>Preview address for an http or https site; <c>null</c> when previews are not configured.</summary>
    /// <param name="siteUri">Site address.</param>
    Uri? BuildPreviewUri(Uri siteUri);
}
