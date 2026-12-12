using Ailot.Application;
using Ailot.Infrastructure.Analysis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Analysis;

/// <summary>
/// The analysis queue is built by the composition root: the service and the job handler must be
/// resolvable and the limits validated at startup, so a bad value fails the launch, not a visitor.
/// </summary>
public class AnalysisRegistrationTests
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
    public void AddInfrastructure_RegistersAnalysisServiceAndJobHandler()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
        Assert.IsType<CompanyAnalysisService>(provider.GetRequiredService<ICompanyAnalysisService>());
        Assert.Contains(provider.GetServices<IJobHandler>(),
            handler => handler.Type == CompanyAnalysisService.JobType);
    }

    [Fact]
    public void AddInfrastructure_InvalidRetention_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Analysis:RetentionDays"] = "0",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("RetentionDays", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_InvalidSourceLimit_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Analysis:MaxSources"] = "0",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("MaxSources", exception.Message);
    }
}
