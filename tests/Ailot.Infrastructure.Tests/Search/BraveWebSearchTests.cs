using System.Net;
using System.Text;
using Ailot.Infrastructure.Search;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Search;

public class BraveWebSearchTests
{
    private static SearchOptions DefaultOptions() => new()
    {
        Endpoint = "https://search.test/res/v1/web/search",
        ApiKey = "test-search-key",
        MaxResults = 8,
        TimeoutSeconds = 5,
    };

    private static (BraveWebSearch Client, CapturingHandler Handler) Create(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder,
        SearchOptions? options = null)
    {
        var handler = new CapturingHandler(responder);
        var client = new BraveWebSearch(
            new HttpClient(handler),
            Options.Create(options ?? DefaultOptions()),
            NullLogger<BraveWebSearch>.Instance);

        return (client, handler);
    }

    private static HttpResponseMessage Results(params (string Url, string Title, string Snippet)[] items)
    {
        var results = items.Select(item => new
        {
            url = item.Url,
            title = item.Title,
            description = item.Snippet,
        });

        var body = System.Text.Json.JsonSerializer.Serialize(new { web = new { results } });
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
    }

    [Fact]
    public async Task SearchAsync_ReturnsResultsAndSendsQueryWithKey()
    {
        var (client, handler) = Create((_, _) => Task.FromResult(Results(
            ("https://romashka.ru", "Ромашка", "описание один"),
            ("http://romashka.ru/about", "О компании", "описание два"))));

        var results = await client.SearchAsync("ООО Ромашка отзывы", 5, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal("https://romashka.ru", results[0].Url);
        Assert.Equal("Ромашка", results[0].Title);
        Assert.Equal("описание один", results[0].Snippet);
        Assert.True(client.IsConfigured);

        Assert.Equal("test-search-key", handler.SubscriptionToken);
        Assert.NotNull(handler.RequestUri);
        var decodedQuery = Uri.UnescapeDataString(new Uri(handler.RequestUri!).Query);
        Assert.Contains("q=ООО Ромашка отзывы", decodedQuery);
        Assert.Contains("count=5", decodedQuery);
    }

    [Fact]
    public async Task SearchAsync_ResultCountIsCappedBySettings()
    {
        var options = DefaultOptions();
        options.MaxResults = 2;
        var (client, _) = Create(
            (_, _) => Task.FromResult(Results(
                ("https://one.ru", "1", "a"),
                ("https://two.ru", "2", "b"),
                ("https://three.ru", "3", "c"))),
            options);

        var results = await client.SearchAsync("запрос", 50, CancellationToken.None);

        Assert.Equal(2, results.Count);
    }

    [Fact]
    public async Task SearchAsync_NonHttpResults_AreSkipped()
    {
        var (client, _) = Create((_, _) => Task.FromResult(Results(
            ("ftp://bad.example/", "плохой", "a"),
            ("https://good.ru", "хороший", "b"))));

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.Single(results);
        Assert.Equal("https://good.ru", results[0].Url);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task SearchAsync_ErrorStatus_ReturnsEmptyWithoutThrowing(HttpStatusCode status)
    {
        var (client, _) = Create((_, _) => Task.FromResult(new HttpResponseMessage(status)));

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchAsync_MalformedAnswer_ReturnsEmpty()
    {
        var (client, _) = Create((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not json", Encoding.UTF8, "application/json"),
        }));

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchAsync_EmptyResults_ReturnsEmpty()
    {
        var (client, _) = Create((_, _) => Task.FromResult(Results()));

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchAsync_TimeBudgetExceeded_ReturnsEmpty()
    {
        var options = DefaultOptions();
        options.TimeoutSeconds = 1;
        var (client, _) = Create(
            async (_, cancellationToken) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                return Results(("https://late.ru", "поздно", "a"));
            },
            options);

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchAsync_UnreachableService_ReturnsEmpty()
    {
        var (client, _) = Create((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("нет связи")));

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.Empty(results);
    }

    [Theory]
    [InlineData("", 5)]
    [InlineData("   ", 5)]
    public async Task SearchAsync_EmptyQuery_Throws(string query, int maxResults)
    {
        var (client, _) = Create((_, _) => Task.FromResult(Results()));

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SearchAsync(query, maxResults, CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_NonPositiveMaxResults_Throws()
    {
        var (client, _) = Create((_, _) => Task.FromResult(Results()));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.SearchAsync("запрос", 0, CancellationToken.None));
    }

    [Fact]
    public async Task NotConfiguredClient_IsNotConfiguredAndReturnsEmptyList()
    {
        var client = new NotConfiguredWebSearch();

        var results = await client.SearchAsync("запрос", 5, CancellationToken.None);

        Assert.False(client.IsConfigured);
        Assert.Empty(results);
    }

    private sealed class CapturingHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }

        public string? SubscriptionToken { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            SubscriptionToken = request.Headers.TryGetValues("X-Subscription-Token", out var values)
                ? values.FirstOrDefault()
                : null;

            return responder(request, cancellationToken);
        }
    }
}
