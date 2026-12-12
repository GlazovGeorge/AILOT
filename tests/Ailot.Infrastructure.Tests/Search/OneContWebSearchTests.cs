using System.Net;
using System.Text;
using Ailot.Infrastructure.Search;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Search;

public class OneContWebSearchTests
{
    private static OneContWebSearch Create(HttpMessageHandler handler, SearchOptions? options = null)
    {
        var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        return new OneContWebSearch(
            http,
            Options.Create(options ?? new SearchOptions { Provider = "onecont", TimeoutSeconds = 5 }),
            NullLogger<OneContWebSearch>.Instance);
    }

    private const string SearchHtml = """
        <html><body>
        <h1 class="h2">Результаты поиска по запросу «экспрус»</h1>
        <div class="search-result-item ">
            <a class="search-result-item__wrapper" href="/contragent/1172375070999">
                <div class="search-result-item__wrapper__title">
                    <span class="search-result-item__wrapper__title__text">ООО &quot;ЭКСПРУС&quot;</span>
                </div>
                <div class="search-result-item__wrapper__text ng-star-inserted">Краснодарский Край, г. Краснодар</div>
                <div class="search-result-item__wrapper__text ng-star-inserted"> Разработка программного обеспечения </div>
            </a>
        </div>
        <div class="search-result-item ">
            <a class="search-result-item__wrapper" href="/contragent/1127746176458">
                <div class="search-result-item__wrapper__title">
                    <span class="search-result-item__wrapper__title__text">ООО &quot;ЭКСПРУС ПЛЮС&quot;</span>
                </div>
                <div class="search-result-item__wrapper__text ng-star-inserted">Москва</div>
            </a>
        </div>
        </body></html>
        """;

    [Fact]
    public async Task SearchAsync_ParsesCompanyCards()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(SearchHtml, Encoding.UTF8, "text/html"),
        });

        var results = await Create(handler).SearchAsync("экспрус", 5, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal("https://www.1cont.ru/contragent/1172375070999", results[0].Url);
        Assert.Equal("ООО \"ЭКСПРУС\"", results[0].Title);
        Assert.Contains("Краснодар", results[0].Snippet);
        Assert.Equal("https://www.1cont.ru/contragent/1127746176458", results[1].Url);
    }

    [Fact]
    public async Task SearchAsync_LimitsResults()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(SearchHtml, Encoding.UTF8, "text/html"),
        });

        Assert.Single(await Create(handler).SearchAsync("экспрус", 1, CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_NonSuccess_ReturnsEmpty()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        Assert.Empty(await Create(handler).SearchAsync("экспрус", 5, CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_EmptyPage_ReturnsEmpty()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html><body>Ничего не найдено</body></html>", Encoding.UTF8, "text/html"),
        });

        Assert.Empty(await Create(handler).SearchAsync("экспрус", 5, CancellationToken.None));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handle) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(handle(request));
    }
}
