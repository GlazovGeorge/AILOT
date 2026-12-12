using Ailot.Infrastructure.Preview;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Preview;

public class TemplatePreviewTests
{
    private static TemplatePreview Create(string? template)
    {
        return new TemplatePreview(
            Options.Create(new PreviewOptions { Template = template ?? string.Empty }),
            NullLogger<TemplatePreview>.Instance);
    }

    [Fact]
    public void BuildPreviewUri_HttpSite_Builds400By250Address()
    {
        var preview = Create("https://image.test/get/width/400/crop/250/{url}");
        var site = new Uri("https://romashka.ru/about?from=search");

        var uri = preview.BuildPreviewUri(site);

        Assert.NotNull(uri);
        var address = uri!.ToString();
        Assert.Contains("width/400/crop/250", address);
        Assert.Contains(Uri.EscapeDataString(site.ToString()), address);
    }

    [Fact]
    public void BuildPreviewUri_DefaultTemplate_UsesTheConfiguredProvider()
    {
        var preview = new TemplatePreview(
            Options.Create(new PreviewOptions()),
            NullLogger<TemplatePreview>.Instance);

        var uri = preview.BuildPreviewUri(new Uri("http://romashka.ru/"));

        Assert.NotNull(uri);
        Assert.StartsWith("https://image.thum.io/get/width/400/crop/250/", uri!.ToString());
    }

    [Fact]
    public void BuildPreviewUri_NonHttpSite_ReturnsNull()
    {
        var preview = Create("https://image.test/{url}");

        Assert.Null(preview.BuildPreviewUri(new Uri("ftp://romashka.ru/")));
    }

    [Fact]
    public void BuildPreviewUri_EmptyTemplate_ReturnsNullWithoutException()
    {
        var preview = Create(string.Empty);

        Assert.Null(preview.BuildPreviewUri(new Uri("https://romashka.ru/")));
    }

    [Fact]
    public void BuildPreviewUri_TemplateWithoutPlaceholder_ReturnsNull()
    {
        var preview = Create("https://image.test/get/width/400/crop/250/");

        Assert.Null(preview.BuildPreviewUri(new Uri("https://romashka.ru/")));
    }

    [Theory]
    [InlineData("not a url/{url}")]
    [InlineData("ftp://image.test/{url}")]
    [InlineData("/{url}")]
    public void BuildPreviewUri_TemplateWithInvalidResult_ReturnsNull(string template)
    {
        var preview = Create(template);

        Assert.Null(preview.BuildPreviewUri(new Uri("https://romashka.ru/")));
    }

    [Fact]
    public void BuildPreviewUri_CustomTemplate_IsUsed()
    {
        var preview = Create("https://shot.test/thumb?site={url}&w=400&h=250");

        var uri = preview.BuildPreviewUri(new Uri("https://romashka.ru/"));

        Assert.NotNull(uri);
        Assert.Equal("shot.test", uri!.Host);
        Assert.Contains("w=400&h=250", uri.Query);
    }
}
