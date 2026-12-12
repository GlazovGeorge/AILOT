using Ailot.Application;
using Ailot.Infrastructure.Identification;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Identification;

/// <summary>
/// The identification service and its limits are built by the composition root: the service must be
/// resolvable and the limits must be validated at startup, so a bad value fails at launch and not in
/// the middle of a visitor's request.
/// </summary>
public class IdentificationRegistrationTests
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
    public void AddInfrastructure_RegistersIdentifierAndValidLimits()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
        var identifier = provider.GetRequiredService<ICompanyIdentifier>();

        Assert.IsType<CompanyIdentifier>(identifier);
    }

    [Fact]
    public void AddInfrastructure_InvalidIdentificationTimeout_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Analysis:IdentificationTimeoutSeconds"] = "0",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("IdentificationTimeoutSeconds", exception.Message);
    }
}
