using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Persistence;

/// <summary>
/// Truncates every data table in <c>market2_test</c> before a test runs, so tests never see rows
/// left behind by earlier runs — accumulated rows made count- and page-based assertions fail
/// intermittently. Table list comes from <c>information_schema</c>, not a hardcoded list, so a
/// new table needs no fixture change.
/// </summary>
internal static class DatabaseCleaner
{
    public static async Task CleanAsync()
    {
        await using var db = TestDbContextFactory.Create();

        var tables = await db.Database
            .SqlQuery<string>(
                $"""
                 SELECT table_name AS "Value" FROM information_schema.tables
                 WHERE table_schema = 'public' AND table_type = 'BASE TABLE' AND table_name <> '__EFMigrationsHistory'
                 """)
            .ToListAsync();

        if (tables.Count == 0)
        {
            return;
        }

        var tableList = string.Join(", ", tables.Select(table => $"\"{table}\""));
        var truncateSql = "TRUNCATE TABLE " + tableList + " RESTART IDENTITY CASCADE";
        await db.Database.ExecuteSqlRawAsync(truncateSql);
    }
}
