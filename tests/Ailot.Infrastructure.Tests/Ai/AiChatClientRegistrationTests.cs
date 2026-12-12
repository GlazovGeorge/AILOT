using Ailot.Application;
using Ailot.Infrastructure.Ai;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Ai;

/// <summary>
/// The gateway client is chosen by configuration: no token means the honest "not configured" client,
/// a token means the real OpenAI-compatible client. The tests build the composition root, not the
/// client by hand, because that is what runs in production.
/// </summary>
public class AiChatClientRegistrationTests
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
    public void AddInfrastructure_NoToken_RegistersNotConfiguredClient()
    {
        using var provider = BuildProvider();

        var client = provider.GetRequiredService<IAiChatClient>();

        Assert.IsType<NotConfiguredAiChatClient>(client);
        Assert.False(client.IsConfigured);
    }

    [Fact]
    public void AddInfrastructure_WithToken_RegistersGatewayClient()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Ai:Token"] = "test-token",
        });

        var client = provider.GetRequiredService<IAiChatClient>();

        Assert.IsType<OpenAiCompatibleChatClient>(client);
        Assert.True(client.IsConfigured);
    }

    [Fact]
    public void AddInfrastructure_EmptyAddressWithToken_RegistersNotConfiguredClient()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Ai:Token"] = "test-token",
            ["Ai:Address"] = string.Empty,
        });

        Assert.IsType<NotConfiguredAiChatClient>(provider.GetRequiredService<IAiChatClient>());
    }

    [Fact]
    public void AddInfrastructure_InvalidTimeout_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Ai:TimeoutSeconds"] = "0",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("TimeoutSeconds", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_InvalidAddress_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Ai:Address"] = "not a url",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("Address", exception.Message);
    }
}
