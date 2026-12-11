using Ailot.Application;
using Ailot.Infrastructure.Research;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Tests.Research;

/// <summary>The researcher is built by the composition root, not only by the tests above.</summary>
public class ResearchRegistrationTests
{
    [Fact]
    public void AddInfrastructure_RegistersResearcher()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Ailot"] = "Host=127.0.0.1;Port=5432;Database=ailot_test;Username=ailot_dev",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();

        var researcher = provider.GetRequiredService<ICompanyResearcher>();

        Assert.IsType<CompanyResearcherService>(researcher);
    }
}
