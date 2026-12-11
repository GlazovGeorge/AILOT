using System.Net;
using System.Text;
using Ailot.Infrastructure.Web;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Web;

public class HttpPageCollectorTests
{
    private const string PublicIp = "93.184.216.34";

    private static Uri PublicPage(string path = "/") => new($"http://{PublicIp}{path}");

    private static HttpResponseMessage Html(string html) =>
        new(HttpStatusCode.OK) { Content = new StringContent(html, Encoding.UTF8, "text/html") };

    private static HttpResponseMessage Plain(string text) =>
        new(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, "text/plain") };

    private static HttpResponseMessage Redirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        return response;
    }

    private static HttpResponseMessage NotFound() => new(HttpStatusCode.NotFound);

    private static (HttpPageCollector Collector, StubHttpMessageHandler Handler) Create(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder,
        PageCollectorOptions? options = null)
    {
        var handler = new StubHttpMessageHandler(responder);
        var collector = new HttpPageCollector(
            new HttpClient(handler),
            Options.Create(options ?? new PageCollectorOptions()),
            new RobotsPolicyCache(),
            NullLogger<HttpPageCollector>.Instance);

        return (collector, handler);
    }

    private static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Site(
        string page, string robots = "")
    {
        return (request, _) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path == "/robots.txt")
            {
                return Task.FromResult(robots.Length == 0 ? NotFound() : Plain(robots));
            }

            return Task.FromResult(Html(page));
        };
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://10.0.0.1/")]
    [InlineData("http://172.16.0.1/")]
    [InlineData("http://192.168.1.10/")]
    [InlineData("http://169.254.1.1/")]
    [InlineData("http://100.64.0.1/")]
    [InlineData("http://0.0.0.0/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[fe80::1]/")]
    [InlineData("http://[fd00::1]/")]
    public async Task FetchAsync_NonPublicAddress_IsRefusedWithoutRequest(string url)
    {
        var (collector, handler) = Create((_, _) =>
            throw new InvalidOperationException("A non-public address must never be requested."));

        var page = await collector.FetchAsync(new Uri(url), CancellationToken.None);

        Assert.Null(page);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("ftp://example.com/")]
    [InlineData("http://93.184.216.34:8080/")]
    [InlineData("http://93.184.216.34:22/")]
    public async Task FetchAsync_UnsupportedSchemeOrPort_IsRefused(string url)
    {
        var (collector, handler) = Create((_, _) =>
            throw new InvalidOperationException("An unsupported address must never be requested."));

        var page = await collector.FetchAsync(new Uri(url), CancellationToken.None);

        Assert.Null(page);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task FetchAsync_HtmlPage_ReturnsTitleAndTextWithoutScripts()
    {
        const string html = """
            <html><head><title> Ромашка </title><style>.x{color:red}</style></head>
            <body><h1>Текст</h1><script>SECRET-CONTENT</script> страницы</body></html>
            """;

        var (collector, _) = Create(Site(html));

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.NotNull(page);
        Assert.Equal("Ромашка", page!.Title);
        Assert.Contains("Текст", page.Text);
        Assert.Contains("страницы", page.Text);
        Assert.DoesNotContain("SECRET-CONTENT", page.Text);
        Assert.DoesNotContain("color", page.Text);
    }

    [Fact]
    public async Task FetchAsync_RobotsDisallow_RefusesPageAndAllowsOther()
    {
        const string html = "<html><head><title>Страница</title></head><body>Текст</body></html>";
        const string robots = "User-agent: *\nDisallow: /private";

        var (collector, _) = Create(Site(html, robots));

        var refused = await collector.FetchAsync(PublicPage("/private/about"), CancellationToken.None);
        var allowed = await collector.FetchAsync(PublicPage("/public"), CancellationToken.None);

        Assert.Null(refused);
        Assert.NotNull(allowed);
    }

    [Fact]
    public async Task FetchAsync_RobotsOfAnotherAgent_DoesNotApply()
    {
        const string html = "<html><head><title>Страница</title></head><body>Текст</body></html>";
        const string robots = "User-agent: Googlebot\nDisallow: /private";

        var (collector, _) = Create(Site(html, robots));

        var page = await collector.FetchAsync(PublicPage("/private/about"), CancellationToken.None);

        Assert.NotNull(page);
    }

    [Fact]
    public async Task FetchAsync_RobotsFetchedOncePerHost()
    {
        var (collector, handler) = Create(Site("<html><body>Текст</body></html>"));

        await collector.FetchAsync(PublicPage("/first"), CancellationToken.None);
        await collector.FetchAsync(PublicPage("/second"), CancellationToken.None);

        Assert.Equal(1, handler.Requests.Count(request => request.AbsolutePath == "/robots.txt"));
    }

    [Fact]
    public async Task FetchAsync_RedirectToNonPublicAddress_IsRefused()
    {
        var (collector, _) = Create((request, _) => Task.FromResult(
            request.RequestUri!.AbsolutePath == "/robots.txt"
                ? NotFound()
                : Redirect("http://127.0.0.1/")));

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_RelativeRedirect_IsFollowed()
    {
        var (collector, _) = Create((request, _) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path == "/robots.txt")
            {
                return Task.FromResult(NotFound());
            }

            return Task.FromResult(path == "/old"
                ? Redirect("/new")
                : Html("<html><head><title>Новая</title></head><body>Текст</body></html>"));
        });

        var page = await collector.FetchAsync(PublicPage("/old"), CancellationToken.None);

        Assert.NotNull(page);
        Assert.Equal("Новая", page!.Title);
    }

    [Fact]
    public async Task FetchAsync_TooManyRedirects_IsRefused()
    {
        var options = new PageCollectorOptions { MaxRedirects = 2 };
        var (collector, _) = Create((request, _) => Task.FromResult(
            request.RequestUri!.AbsolutePath == "/robots.txt"
                ? NotFound()
                : Redirect("/next")), options);

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_OversizedPage_IsRefused()
    {
        var options = new PageCollectorOptions { MaxPageBytes = 50 };
        var (collector, _) = Create(Site(new string('a', 500)), options);

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_NonPageContentType_IsRefused()
    {
        var (collector, _) = Create((request, _) => Task.FromResult(
            request.RequestUri!.AbsolutePath == "/robots.txt"
                ? NotFound()
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("pdf", Encoding.UTF8, "application/pdf"),
                }));

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_NotFound_ReturnsNull()
    {
        var (collector, _) = Create((_, _) => Task.FromResult(NotFound()));

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_TimeBudgetExceeded_ReturnsNull()
    {
        var options = new PageCollectorOptions { TimeoutSeconds = 1 };
        var (collector, _) = Create(async (request, cancellationToken) =>
        {
            if (request.RequestUri!.AbsolutePath == "/robots.txt")
            {
                return NotFound();
            }

            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            return Html("<html><body>Текст</body></html>");
        }, options);

        var page = await collector.FetchAsync(PublicPage(), CancellationToken.None);

        Assert.Null(page);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return responder(request, cancellationToken);
        }
    }
}
