using System.Net;
using System.Text;
using System.Text.Json;
using Ailot.Infrastructure.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Ai;

public class OpenAiCompatibleChatClientTests
{
    private static AiOptions DefaultOptions() => new()
    {
        Address = "https://ai.test/v1",
        Token = "test-token",
        Model = "test-model",
        TimeoutSeconds = 5,
        MaxInputChars = 40_000,
    };

    private static (OpenAiCompatibleChatClient Client, CapturingHandler Handler) Create(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder,
        AiOptions? options = null)
    {
        var handler = new CapturingHandler(responder);
        var client = new OpenAiCompatibleChatClient(
            new HttpClient(handler),
            Options.Create(options ?? DefaultOptions()),
            NullLogger<OpenAiCompatibleChatClient>.Instance);

        return (client, handler);
    }

    private static HttpResponseMessage Answer(string content)
    {
        var body = JsonSerializer.Serialize(new
        {
            choices = new[] { new { message = new { role = "assistant", content } } },
        });

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
    }

    [Fact]
    public async Task CompleteAsync_SendsOpenAiCompatibleRequest_AndReturnsAnswer()
    {
        var (client, handler) = Create((_, _) => Task.FromResult(Answer("готовый ответ")));

        var answer = await client.CompleteAsync("система", "вопрос", 200, CancellationToken.None);

        Assert.Equal("готовый ответ", answer);
        Assert.Equal("Bearer test-token", handler.Authorization);
        Assert.NotNull(handler.RequestUri);
        Assert.EndsWith("/v1/chat/completions", new Uri(handler.RequestUri!).AbsolutePath);
        Assert.False(string.IsNullOrWhiteSpace(handler.Body));

        using var request = JsonDocument.Parse(handler.Body!);
        Assert.Equal("test-model", request.RootElement.GetProperty("model").GetString());
        Assert.Equal(0, request.RootElement.GetProperty("temperature").GetInt32());
        Assert.Equal(200, request.RootElement.GetProperty("max_tokens").GetInt32());

        var messages = request.RootElement.GetProperty("messages");
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("система", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("вопрос", messages[1].GetProperty("content").GetString());
        Assert.False(request.RootElement.TryGetProperty("reasoning_effort", out _));
    }

    [Fact]
    public async Task CompleteAsync_ReasoningEffortConfigured_IsSent()
    {
        var options = DefaultOptions();
        options.ReasoningEffort = "none";
        var (client, handler) = Create((_, _) => Task.FromResult(Answer("ответ")), options);

        await client.CompleteAsync("система", "вопрос", 200, CancellationToken.None);

        using var request = JsonDocument.Parse(handler.Body!);
        Assert.Equal("none", request.RootElement.GetProperty("reasoning_effort").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, 401)]
    [InlineData(HttpStatusCode.InternalServerError, 500)]
    public async Task CompleteAsync_ErrorStatus_ThrowsWithReason(HttpStatusCode status, int expectedCode)
    {
        var (client, _) = Create((_, _) => Task.FromResult(new HttpResponseMessage(status)));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CompleteAsync("система", "вопрос", 100, CancellationToken.None));

        Assert.Contains(expectedCode.ToString(), exception.Message);
    }

    [Fact]
    public async Task CompleteAsync_EmptyContent_Throws()
    {
        var (client, _) = Create((_, _) => Task.FromResult(Answer(string.Empty)));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CompleteAsync("система", "вопрос", 100, CancellationToken.None));

        Assert.Contains("пустой", exception.Message);
    }

    [Fact]
    public async Task CompleteAsync_NoChoices_Throws()
    {
        var (client, _) = Create((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"choices":[]}""", Encoding.UTF8, "application/json"),
        }));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CompleteAsync("система", "вопрос", 100, CancellationToken.None));
    }

    [Fact]
    public async Task CompleteAsync_MalformedAnswer_Throws()
    {
        var (client, _) = Create((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not json at all", Encoding.UTF8, "application/json"),
        }));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CompleteAsync("система", "вопрос", 100, CancellationToken.None));

        Assert.Contains("неразборчивый", exception.Message);
    }

    [Fact]
    public async Task CompleteAsync_TimeBudgetExceeded_Throws()
    {
        var options = DefaultOptions();
        options.TimeoutSeconds = 1;
        var (client, _) = Create(
            async (_, cancellationToken) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                return Answer("поздно");
            },
            options);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CompleteAsync("система", "вопрос", 100, CancellationToken.None));

        Assert.Contains("не ответил", exception.Message);
    }

    [Fact]
    public async Task NotConfiguredClient_IsNotConfiguredAndThrows()
    {
        var client = new NotConfiguredAiChatClient();

        Assert.False(client.IsConfigured);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.CompleteAsync("система", "вопрос", 100, CancellationToken.None));
        Assert.Contains("не настроен", exception.Message);
    }

    [Theory]
    [InlineData("", "вопрос")]
    [InlineData("система", "")]
    public async Task CompleteAsync_EmptyPrompt_Throws(string systemPrompt, string userPrompt)
    {
        var (client, _) = Create((_, _) => Task.FromResult(Answer("ответ")));

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.CompleteAsync(systemPrompt, userPrompt, 100, CancellationToken.None));
    }

    private sealed class CapturingHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }

        public string? Authorization { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return await responder(request, cancellationToken);
        }
    }
}
