using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Market benchmarks by the classes of the solutions: the aggregated prices, the pilot terms and the KPI
/// of the platform against the market values. The groups below the minimum sample are suppressed, the
/// benchmarks are anonymous and filtered by the industry.
/// </summary>
public sealed class BenchmarksModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Active industry filter.</summary>
    public string? Industry { get; private set; }

    /// <summary>Industries of the catalog.</summary>
    public IReadOnlyList<string> Industries { get; private set; } = [];

    /// <summary>Median price of the solution.</summary>
    public BenchmarkCalculator.Metric Price { get; private set; } = new("Медианная цена решения", "₽", 0, 0, true);

    /// <summary>Median term of the confirmed pilot.</summary>
    public BenchmarkCalculator.Metric PilotDays { get; private set; } = new("Медианный срок пилота", "дней", 0, 0, true);

    /// <summary>Share of the confirmed pilots.</summary>
    public BenchmarkCalculator.Metric ConfirmedShare { get; private set; } = new("Доля подтверждённых пилотов", "%", 0, 0, true);

    /// <summary>Minimum sample of the benchmark, a platform setting.</summary>
    public int MinSample { get; private set; }

    /// <summary>Market median price, a platform setting.</summary>
    public decimal MarketPriceRubles { get; private set; }

    /// <summary>Market pilot term, a platform setting.</summary>
    public decimal MarketPilotDays { get; private set; }

    /// <summary>Market confirmed share, a platform setting.</summary>
    public decimal MarketConfirmedShare { get; private set; }

    public async Task OnGetAsync(string? industry, CancellationToken cancellationToken)
    {
        Industry = string.IsNullOrWhiteSpace(industry) ? null : industry.Trim();
        MinSample = configuration.GetValue("Platform:Benchmarks:MinSample", 3);
        MarketPriceRubles = configuration.GetValue("Platform:Benchmarks:MarketPriceRubles", 180_000);
        MarketPilotDays = configuration.GetValue("Platform:Benchmarks:MarketPilotDays", 28);
        MarketConfirmedShare = configuration.GetValue("Platform:Benchmarks:MarketConfirmedShare", 55);

        var products = await db.Products
            .Where(product => product.IsActive)
            .Select(product => new { product.PriceKopecks, product.Industry })
            .ToListAsync(cancellationToken);
        Industries = products
            .Select(product => product.Industry)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct()
            .OrderBy(value => value)
            .ToList();
        var filteredProducts = Industry is null
            ? products
            : products.Where(product => product.Industry == Industry).ToList();
        Price = BenchmarkCalculator.Build(
            "Медианная цена решения",
            "₽",
            filteredProducts.Select(product => product.PriceKopecks / 100m).ToList(),
            MinSample);

        var sellers = await db.Sellers
            .Select(seller => new { seller.UserId, seller.Industries })
            .ToListAsync(cancellationToken);
        var pilots = await db.Pilots
            .Select(pilot => new { pilot.ExecutorUserId, pilot.Status, pilot.CreatedAtUtc, pilot.CustomerConfirmedAtUtc, pilot.UpdatedAtUtc })
            .ToListAsync(cancellationToken);
        var filteredPilots = pilots
            .Where(pilot =>
            {
                if (Industry is null)
                {
                    return true;
                }

                var seller = sellers.FirstOrDefault(item => item.UserId == pilot.ExecutorUserId);
                return seller?.Industries?.Contains(Industry, StringComparison.Ordinal) == true;
            })
            .ToList();

        var terms = filteredPilots
            .Where(pilot => pilot.Status == PilotStatus.Confirmed)
            .Select(pilot => (decimal)Math.Max(0, ((pilot.CustomerConfirmedAtUtc ?? pilot.UpdatedAtUtc) - pilot.CreatedAtUtc).TotalDays))
            .ToList();
        PilotDays = BenchmarkCalculator.Build("Медианный срок пилота", "дней", terms, MinSample);

        var confirmed = filteredPilots.Count(pilot => pilot.Status == PilotStatus.Confirmed);
        var failed = filteredPilots.Count(pilot => pilot.Status == PilotStatus.Failed);
        var shareSamples = Enumerable.Repeat(100m, confirmed).Concat(Enumerable.Repeat(0m, failed)).ToList();
        ConfirmedShare = BenchmarkCalculator.Build("Доля подтверждённых пилотов", "%", shareSamples, MinSample);
    }
}
