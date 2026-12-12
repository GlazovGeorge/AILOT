using Ailot.Application;
using Ailot.Infrastructure.Search;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Search;

/// <summary>
/// The search client is chosen by configuration: no key means the honest "not configured" client, a key
/// means the Brave client. The tests build the composition root, not the client by hand.
/// </summary>
public class WebSearchRegistrationTests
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
    public void AddInfrastructure_NoKey_RegistersNotConfiguredSearch()
    {
        using var provider = BuildProvider();

        var search = provider.GetRequiredService<IWebSearch>();

        Assert.IsType<NotConfiguredWebSearch>(search);
        Assert.False(search.IsConfigured);
    }

    [Fact]
    public void AddInfrastructure_WithKey_RegistersBraveSearch()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:ApiKey"] = "test-search-key",
        });

        var search = provider.GetRequiredService<IWebSearch>();

        Assert.IsType<BraveWebSearch>(search);
        Assert.True(search.IsConfigured);
    }

    [Fact]
    public void AddInfrastructure_BingProvider_RegistersKeylessBingSearch()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:Provider"] = "bing",
        });

        var search = provider.GetRequiredService<IWebSearch>();

        Assert.IsType<BingWebSearch>(search);
        Assert.True(search.IsConfigured);
    }

    [Fact]
    public void AddInfrastructure_OneContProvider_RegistersRegistryCompanySearch()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:Provider"] = "onecont",
        });

        var search = provider.GetRequiredService<IWebSearch>();

        Assert.IsType<OneContWebSearch>(search);
        Assert.True(search.IsConfigured);
    }

    [Fact]
    public void AddInfrastructure_InvalidOneContEndpoint_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:Provider"] = "onecont",
            ["Search:OneContEndpoint"] = "not a url",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("OneContEndpoint", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_UnknownProvider_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:Provider"] = "google",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("Provider", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_InvalidBingEndpoint_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:Provider"] = "bing",
            ["Search:BingEndpoint"] = "not a url",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("BingEndpoint", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_InvalidTimeout_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:TimeoutSeconds"] = "0",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("TimeoutSeconds", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_InvalidEndpoint_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Search:Endpoint"] = "not a url",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("Endpoint", exception.Message);
    }
}
