using Microsoft.EntityFrameworkCore;
using Market.Infrastructure.Persistence;

namespace Market.Infrastructure.Tests.Persistence;

/// <summary>
/// Настоящий PostgreSQL, не поставщик In-Memory — <c>xmin</c>, системный столбец конфликта
/// параллельного редактирования, In-Memory о нём не знает и не бросит
/// <see cref="Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException"/> на устаревшем токене.
/// База — <c>market2_test</c> на общем PostgreSQL машины, отдельная от <c>market2</c> разработки;
/// миграция накатана заранее (см. GUIDE.md). Строку берём из переменной окружения
/// <c>MARKET_TEST_DB</c>; нет переменной — умолчание: общий сервер на 127.0.0.1:5432 без пароля.
/// Пароля в коде нет: Npgsql сам берёт его из <c>PGPASSWORD</c> или файла pgpass, а без них
/// тест падает ошибкой входа на этот же адрес, никуда больше не уходя.
/// </summary>
internal static class TestDbContextFactory
{
    internal const string ConnectionStringVariable = "MARKET_TEST_DB";

    internal const string DefaultConnectionString = "Host=127.0.0.1;Port=5432;Database=market2_test;Username=market_dev";

    // internal, не private — тестам, поднимающим свой мини-контейнер DI поверх этой же базы
    // (например, BackgroundJobWorkerTests), нужна строка подключения, а не только готовый контекст.
    internal static string ConnectionString { get; } =
        Environment.GetEnvironmentVariable(ConnectionStringVariable) is { Length: > 0 } s ? s : DefaultConnectionString;

    public static MarketDbContext Create()
    {
        var options = new DbContextOptionsBuilder<MarketDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new MarketDbContext(options);
    }
}
