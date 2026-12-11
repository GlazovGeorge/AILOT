using Market.Application;
using Market.Web.Routing;
using Microsoft.AspNetCore.Http;

namespace Market.Web.Tests.Routing;

public class ReferralLinkTests
{
    [Fact]
    public async Task TryHandleAsync_AcceptedCode_SetsCookieAndRedirectsWithoutRefKeepingOtherParameters()
    {
        var context = Get("/catalog", "?page=2&ref=abcdefghij0123456789&sort=price");
        var tracker = new FakeTracker(new ReferralVisitAccepted("abcdefghij0123456789", 30));

        var handled = await ReferralLink.TryHandleAsync(context, tracker);

        Assert.True(handled);
        Assert.Equal("abcdefghij0123456789", tracker.RecordedCode);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Equal("/catalog?page=2&sort=price", context.Response.Headers.Location.ToString());
        var cookie = context.Response.Headers.SetCookie.ToString();
        Assert.Contains($"{ReferralLink.CookieName}=abcdefghij0123456789", cookie);
        Assert.Contains("max-age=2592000", cookie);
        Assert.Contains("httponly", cookie);
    }

    [Fact]
    public async Task TryHandleAsync_RejectedCode_RedirectsWithoutCookie()
    {
        var context = Get("/", "?ref=unknown");

        var handled = await ReferralLink.TryHandleAsync(context, new FakeTracker(null));

        Assert.True(handled);
        Assert.Equal("/", context.Response.Headers.Location.ToString());
        Assert.False(context.Response.Headers.ContainsKey("Set-Cookie"));
    }

    [Fact]
    public async Task TryHandleAsync_NoRefParameter_PassesThrough()
    {
        var context = Get("/", "?page=2");
        var tracker = new FakeTracker(null);

        var handled = await ReferralLink.TryHandleAsync(context, tracker);

        Assert.False(handled);
        Assert.Null(tracker.RecordedCode);
    }

    private static DefaultHttpContext Get(string path, string query)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        return context;
    }

    private sealed class FakeTracker(ReferralVisitAccepted? answer) : IReferralTracker
    {
        public string? RecordedCode { get; private set; }

        public Task<ReferralVisitAccepted?> RecordVisitAsync(string code, string? remoteAddress, CancellationToken cancellationToken)
        {
            RecordedCode = code;
            return Task.FromResult(answer);
        }

        public Task<int?> ResolveProgramIdAsync(string? code, CancellationToken cancellationToken) => Task.FromResult<int?>(null);
    }
}
