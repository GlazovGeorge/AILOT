using System.Net;
using System.Text;
using Ailot.Infrastructure.Search;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Search;

public class BingWebSearchTests
{
    private static BingWebSearch Create(HttpMessageHandler handler, SearchOptions? options = null)
    {
        var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        return new BingWebSearch(
            http,
            Options.Create(options ?? new SearchOptions { Provider = "bing", TimeoutSeconds = 5 }),
            NullLogger<BingWebSearch>.Instance);
    }

    private static string RedirectUrl(string target)
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(target)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return $"https://www.bing.com/ck/a?!&&p=abc&ptn=3&u=a1{encoded}&ntb=1";
    }

    private static string Page(params string[] blocks) =>
        "<html><body><ol id=\"b_results\">" + string.Join(string.Empty, blocks) + "</ol></body></html>";

    private static string Block(string href, string title, string snippet = "") =>
        $"<li class=\"b_algo\" data-id iid=SERP.1><h2><a target=\"_blank\" href=\"{WebUtility.HtmlEncode(href)}\">{title}</a></h2>" +
        (snippet.Length == 0 ? string.Empty : $"<div class=\"b_caption\"><p class=\"b_lineclamp2\" data-rslinkclamp-iid=\"\">{snippet}</p></div>") +
        "</li>";

    [Fact]
    public async Task SearchAsync_ParsesRedirectAndDirectResults()
    {
        var html = Page(
            Block(RedirectUrl("https://expus.ru/about"), "Экспрус — о компании",
                "<span class=\"news_dt\">1 января 2026</span>&nbsp;&#0183;&#32;Аудит и <b>консалтинг</b>"),
            Block("https://example.com/page", "Пример результата", "Описание примера"));
        var seenUri = (Uri?)null;
        var handler = new StubHandler(_ =>
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html"),
            };
        });
        var client = Create(handler);
        var handlerWithCapture = new StubHandler(request =>
        {
            seenUri = request.RequestUri;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html"),
            };
        });
        var capturing = Create(handlerWithCapture);

        var results = await capturing.SearchAsync("экспрус", 5, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal("https://expus.ru/about", results[0].Url);
        Assert.Equal("Экспрус — о компании", results[0].Title);
        Assert.Contains("консалтинг", results[0].Snippet);
        Assert.Equal("https://example.com/page", results[1].Url);
        Assert.Contains("q=", seenUri!.Query);
        Assert.Contains("count=5", seenUri.Query);
    }

    [Fact]
    public async Task SearchAsync_LimitsResultsAndSkipsBrokenBlocks()
    {
        var html = Page(
            Block("https://example.com/one", "Первый", "описание"),
            Block("https://example.com/two", "Второй", "описание"),
            Block("https://example.com/three", "Третий", "описание"));
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(html, Encoding.UTF8, "text/html"),
        });

        var results = await Create(handler).SearchAsync("запрос", 2, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal("https://example.com/one", results[0].Url);
        Assert.Equal("https://example.com/two", results[1].Url);
    }

    [Fact]
    public async Task SearchAsync_NonSuccess_ReturnsEmpty()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        Assert.Empty(await Create(handler).SearchAsync("запрос", 5, CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_HtmlWithoutResults_ReturnsEmpty()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html><body>Ничего не найдено</body></html>", Encoding.UTF8, "text/html"),
        });

        Assert.Empty(await Create(handler).SearchAsync("запрос", 5, CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_Timeout_ReturnsEmpty()
    {
        var handler = new StubHandler(async (request, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), token);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var options = new SearchOptions { Provider = "bing", TimeoutSeconds = 1 };

        Assert.Empty(await Create(handler, options).SearchAsync("запрос", 5, CancellationToken.None));
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handle;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handle)
            : this((request, _) => Task.FromResult(handle(request)))
        {
        }

        public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handle) =>
            _handle = handle;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => _handle(request, cancellationToken);
    }
}
