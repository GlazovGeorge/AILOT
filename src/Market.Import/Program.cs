using Market.Import;
using Market.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddUserSecrets<Program>();
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Logging.AddFilter("System", LogLevel.Warning);

var importOptions = new ImportOptions();
builder.Configuration.GetSection("Import").Bind(importOptions);
builder.Services.AddSingleton(importOptions);
builder.Services.AddSingleton(ImportManifest.Load(importOptions.ManifestPath));

builder.Services.AddHttpClient<SourceClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("GLAZOV.MARKET2-import/1.0");
});
builder.Services.AddScoped<CatalogImporter>();
builder.Services.AddInfrastructure(builder.Configuration);

using var host = builder.Build();
using var scope = host.Services.CreateScope();
var importer = scope.ServiceProvider.GetRequiredService<CatalogImporter>();

Console.WriteLine("Импорт каталога GLAZOV.MARKET2 запущен.");
var report = await importer.RunAsync(CancellationToken.None);
report.Print();

return report.SourceSlugCount == 0 ? 1 : 0;
