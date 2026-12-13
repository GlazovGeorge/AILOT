using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Tests.Problems;

public class ProblemCatalogQueriesTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetAreasAsync_ReturnsAreasOrderedByDisplayOrder()
    {
        await using var db = TestDbContextFactory.Create();
        var sales = new ProblemArea("Продажи", 20);
        var service = new ProblemArea("Обслуживание", 10);
        db.ProblemAreas.AddRange(sales, service);
        await db.SaveChangesAsync();

        var queries = new Ailot.Infrastructure.Problems.ProblemCatalogQueries(db);
        var areas = await queries.GetAreasAsync(CancellationToken.None);

        Assert.Equal(["Обслуживание", "Продажи"], areas.Select(area => area.Name).ToArray());
    }

    [Fact]
    public async Task GetProblemsAsync_OnlyActive_FiltersAndIncludesArea()
    {
        await using var db = TestDbContextFactory.Create();
        var sales = new ProblemArea("Продажи", 10);
        var active = new ProblemType(sales, "manual-order-entry", "Заявки вручную", "Каноническое описание", ["Время ответа"]);
        var inactive = new ProblemType(sales, "old-problem", "Старая проблема", "Описание", ["Показатель"], isActive: false);
        db.ProblemAreas.Add(sales);
        db.ProblemTypes.AddRange(active, inactive);
        await db.SaveChangesAsync();

        var queries = new Ailot.Infrastructure.Problems.ProblemCatalogQueries(db);
        var problems = await queries.GetProblemsAsync(onlyActive: true, CancellationToken.None);

        var problem = Assert.Single(problems);
        Assert.Equal("manual-order-entry", problem.Key);
        Assert.Equal("Продажи", problem.AreaName);
        Assert.Equal(["Время ответа"], problem.DefaultIndicators);
    }
}
