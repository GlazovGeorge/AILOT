using Ailot.Application;
using Ailot.Infrastructure.Preview;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Preview;

/// <summary>
/// The preview provider is built by the composition root; the template is validated at startup, so a
/// template without the placeholder fails the launch instead of showing a wrong image.
/// </summary>
public class PreviewRegistrationTests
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
    public void AddInfrastructure_RegistersPreviewAndValidTemplate()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
        var preview = provider.GetRequiredService<ISitePreview>();

        Assert.IsType<TemplatePreview>(preview);
    }

    [Fact]
    public void AddInfrastructure_EmptyTemplate_IsAllowed()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Preview:Template"] = string.Empty,
        });

        provider.GetRequiredService<IStartupValidator>().Validate();
        Assert.Null(provider.GetRequiredService<ISitePreview>().BuildPreviewUri(new Uri("https://romashka.ru/")));
    }

    [Fact]
    public void AddInfrastructure_TemplateWithoutPlaceholder_FailsValidationAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Preview:Template"] = "https://image.test/get/width/400/crop/250/",
        });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("Template", exception.Message);
    }
}
