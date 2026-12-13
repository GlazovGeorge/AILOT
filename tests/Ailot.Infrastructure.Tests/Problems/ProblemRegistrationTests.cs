using Ailot.Application;
using Ailot.Infrastructure.Problems;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Tests.Problems;

/// <summary>
/// The problem catalog and the classifier are built by the composition root; both must be resolvable.
/// </summary>
public class ProblemRegistrationTests
{
    private static ServiceProvider BuildProvider()
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ailot"] = "Host=127.0.0.1;Port=5432;Database=ailot_test;Username=ailot_dev",
        };

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddInfrastructure_RegistersProblemCatalogQueries()
    {
        using var provider = BuildProvider();

        Assert.IsType<ProblemCatalogQueries>(provider.GetRequiredService<IProblemCatalogQueries>());
    }

    [Fact]
    public void AddInfrastructure_RegistersProblemClassifier()
    {
        using var provider = BuildProvider();

        Assert.IsType<ProblemClassifier>(provider.GetRequiredService<IProblemClassifier>());
    }

    [Fact]
    public void AddInfrastructure_RegistersProductProblemQueries()
    {
        using var provider = BuildProvider();

        Assert.IsType<ProductProblemQueries>(provider.GetRequiredService<IProductProblemQueries>());
    }

    [Fact]
    public void AddInfrastructure_RegistersProductProblemsService()
    {
        using var provider = BuildProvider();

        Assert.IsType<ProductProblemsService>(provider.GetRequiredService<IProductProblemsService>());
    }

    [Fact]
    public void AddInfrastructure_RegistersSolutionMatchingService()
    {
        using var provider = BuildProvider();

        Assert.IsType<SolutionMatchingService>(provider.GetRequiredService<ISolutionMatchingService>());
    }
}
