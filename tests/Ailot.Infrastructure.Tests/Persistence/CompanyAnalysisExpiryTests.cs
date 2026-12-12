using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Tests.Persistence;

public class CompanyAnalysisExpiryTests : InfrastructureTestBase
{
    private const string CandidatesJson = """{"candidates":[]}""";

    private static CompanyAnalysis Expired(DateTime createdAtUtc) =>
        new("romashka.ru", CompanyInputKind.Site, CandidatesJson, createdAtUtc, TimeSpan.FromDays(7));

    private static async Task<int> CountAsync()
    {
        await using var db = TestDbContextFactory.Create();
        return await db.CompanyAnalyses.CountAsync();
    }

    [Fact]
    public async Task DeleteExpiredAsync_DeletesOnlyExpiredRows()
    {
        var now = DateTime.UtcNow;

        await using (var db = TestDbContextFactory.Create())
        {
            db.CompanyAnalyses.Add(Expired(now.AddDays(-10)));
            db.CompanyAnalyses.Add(Expired(now.AddDays(-8)));
            db.CompanyAnalyses.Add(Expired(now));
            await db.SaveChangesAsync();
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var deleted = await new Ailot.Infrastructure.Persistence.CompanyAnalysisExpiry(db)
                .DeleteExpiredAsync(10, CancellationToken.None);

            Assert.Equal(2, deleted);
        }

        Assert.Equal(1, await CountAsync());
    }

    [Fact]
    public async Task DeleteExpiredAsync_RespectsMaxRows()
    {
        var now = DateTime.UtcNow;

        await using (var db = TestDbContextFactory.Create())
        {
            db.CompanyAnalyses.Add(Expired(now.AddDays(-10)));
            db.CompanyAnalyses.Add(Expired(now.AddDays(-9)));
            db.CompanyAnalyses.Add(Expired(now.AddDays(-8)));
            await db.SaveChangesAsync();
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var deleted = await new Ailot.Infrastructure.Persistence.CompanyAnalysisExpiry(db)
                .DeleteExpiredAsync(2, CancellationToken.None);

            Assert.Equal(2, deleted);
        }

        Assert.Equal(1, await CountAsync());
    }

    [Fact]
    public async Task DeleteExpiredAsync_NoExpiredRows_ReturnsZero()
    {
        await using (var db = TestDbContextFactory.Create())
        {
            db.CompanyAnalyses.Add(Expired(DateTime.UtcNow));
            await db.SaveChangesAsync();
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var deleted = await new Ailot.Infrastructure.Persistence.CompanyAnalysisExpiry(db)
                .DeleteExpiredAsync(10, CancellationToken.None);

            Assert.Equal(0, deleted);
        }

        Assert.Equal(1, await CountAsync());
    }

    [Fact]
    public async Task DeleteExpiredAsync_MaxRowsOne_DeletesOne()
    {
        var now = DateTime.UtcNow;

        await using (var db = TestDbContextFactory.Create())
        {
            db.CompanyAnalyses.Add(Expired(now.AddDays(-10)));
            db.CompanyAnalyses.Add(Expired(now.AddDays(-9)));
            await db.SaveChangesAsync();
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var deleted = await new CompanyAnalysisExpiry(db).DeleteExpiredAsync(1, CancellationToken.None);

            Assert.Equal(1, deleted);
        }

        Assert.Equal(1, await CountAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task DeleteExpiredAsync_NonPositiveMaxRows_Throws(int maxRows)
    {
        await using var db = TestDbContextFactory.Create();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => new Ailot.Infrastructure.Persistence.CompanyAnalysisExpiry(db)
                .DeleteExpiredAsync(maxRows, CancellationToken.None));
    }
}
