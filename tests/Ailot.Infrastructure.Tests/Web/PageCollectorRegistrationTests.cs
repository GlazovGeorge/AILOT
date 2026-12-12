using System.Net;
using Ailot.Application;
using Ailot.Infrastructure.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Web;

/// <summary>
/// Checks the composition root, not the hand-built collector: the primary handler the DI registers must
/// not follow redirects, and the settings of the collector must be validated at startup. A hand-built
/// collector in the tests above would not catch a registration that leaves automatic redirects on.
/// </summary>
public class PageCollectorRegistrationTests
{
    private static ServiceProvider BuildProvider(Dictionary<string, string?>? overrides = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ailot"] = "Host=127.0.0.1;Port=5432;Database=ailot_test;Username=ailot_dev",
        };

        if (overrides is not null)
        {
            foreach (var pair in overrides)
            {
                settings[pair.Key] = pair.Value;
            }
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void PrimaryHandler_DisablesAutomaticRedirects()
    {
        var handler = PageCollectorHttpHandler.Create();

        var sockets = Assert.IsType<SocketsHttpHandler>(handler);
        Assert.False(sockets.AllowAutoRedirect);
    }

    [Fact]
    public void AddInfrastructure_CollectorClient_ConfiguresPrimaryHandlerWithoutRedirects()
    {
        using var provider = BuildProvider();

        // Walk the real registration of the typed clients: every named client keeps the actions that
        // build its handler chain in production. The collector's client must configure the primary
        // handler with automatic redirects off; removing the ConfigurePrimaryHttpMessageHandler call
        // leaves no such pipeline and the test fails. The factory test above would not notice.
        var monitor = provider.GetRequiredService<IOptionsMonitor<HttpClientFactoryOptions>>();
        var clientNames = provider.GetServices<IConfigureOptions<HttpClientFactoryOptions>>()
            .OfType<ConfigureNamedOptions<HttpClientFactoryOptions>>()
            .Select(configure => configure.Name)
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct()
            .ToList();

        Assert.NotEmpty(clientNames);

        var redirectsDisabled = clientNames
            .Select(name => monitor.Get(name!))
            .Select(factoryOptions =>
            {
                var builder = new TestHttpMessageHandlerBuilder(provider);
                foreach (var action in factoryOptions.HttpMessageHandlerBuilderActions)
                {
                    action(builder);
                }

                return builder.PrimaryHandler as SocketsHttpHandler;
            })
            .Any(handler => handler is { AllowAutoRedirect: false });

        Assert.True(redirectsDisabled, "No HTTP client pipeline disables automatic redirects for the collector.");
    }

    [Fact]
    public void AddInfrastructure_RegistersCollectorAndValidOptions()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
        var collector = provider.GetRequiredService<IPageCollector>();

        Assert.IsType<HttpPageCollector>(collector);
    }

    [Fact]
    public void AddInfrastructure_InvalidTimeBudget_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["PageCollector:TimeoutSeconds"] = "0",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("TimeoutSeconds", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_InvalidUserAgent_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["PageCollector:UserAgent"] = "bad agent with spaces",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("UserAgent", exception.Message);
    }

    /// <summary>Minimal handler builder: the factory actions are applied to it exactly as in production.</summary>
    private sealed class TestHttpMessageHandlerBuilder(IServiceProvider services) : HttpMessageHandlerBuilder
    {
        public override string Name { get; set; } = string.Empty;

        public override HttpMessageHandler PrimaryHandler { get; set; } = new HttpClientHandler();

        public override IList<DelegatingHandler> AdditionalHandlers { get; } = new List<DelegatingHandler>();

        public override IServiceProvider Services { get; } = services;

        public override HttpMessageHandler Build() => PrimaryHandler;
    }
}
