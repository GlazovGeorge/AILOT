using System.Text.Json;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// «Сводный за период» — по продавцам: число заказов, сумма, разбивка по статусам. Числа
/// считаются запросом в БД (одна группировка), не подсчётом в памяти по всем заказам.
/// </summary>
internal sealed class SellerSummaryReportJobHandler(MarketDbContext db, IOptions<JobFilesOptions> options) : IJobHandler
{
    public string Type => "seller-summary-report";

    public string RequiredPermissionKey => ConsolePermissions.ReportsView;

    public async Task<string?> RunAsync(
        BackgroundJobRunContext context, Func<int, CancellationToken, Task> reportProgressAsync,
        CancellationToken cancellationToken)
    {
        var parameters = JsonSerializer.Deserialize<ReportJobParameters>(context.ParametersJson)
            ?? throw new InvalidOperationException("Параметры отчёта не разобраны.");

        var fromUtc = parameters.DateFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtcExclusive = parameters.DateTo.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var rows = await db.Orders.AsNoTracking()
            .Where(o => o.CreatedAtUtc >= fromUtc && o.CreatedAtUtc < toUtcExclusive)
            .Where(o => parameters.SellerId == null || o.SellerId == parameters.SellerId)
            .GroupBy(o => o.SellerId)
            .Select(g => new
            {
                SellerId = g.Key,
                Total = g.Count(),
                SumKopecks = g.Sum(o => o.TotalKopecks),
                New = g.Count(o => o.Status == OrderStatus.New),
                Accepted = g.Count(o => o.Status == OrderStatus.Accepted),
                Completed = g.Count(o => o.Status == OrderStatus.Completed),
                Cancelled = g.Count(o => o.Status == OrderStatus.Cancelled),
            })
            .ToListAsync(cancellationToken);

        await reportProgressAsync(60, cancellationToken);

        var sellerIds = rows.Select(r => r.SellerId).ToList();
        var sellerNames = await db.Sellers.AsNoTracking()
            .Where(s => sellerIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        string[] header = ["Продавец", "Заказов всего", "Сумма", "Новых", "Принято", "Выполнено", "Отменено"];
        var csvRows = rows
            .OrderBy(r => sellerNames.GetValueOrDefault(r.SellerId, "—"))
            .Select(r => (IReadOnlyList<string>)
            [
                sellerNames.GetValueOrDefault(r.SellerId, "Продавец удалён"),
                r.Total.ToString(),
                ReportCsvWriter.Rubles(r.SumKopecks),
                r.New.ToString(),
                r.Accepted.ToString(),
                r.Completed.ToString(),
                r.Cancelled.ToString(),
            ]);

        var bytes = ReportCsvWriter.Write(header, csvRows);
        await reportProgressAsync(90, cancellationToken);

        var fileName = $"seller-summary-{parameters.DateFrom:yyyy-MM-dd}_{parameters.DateTo:yyyy-MM-dd}-{context.JobId}.csv";
        Directory.CreateDirectory(options.Value.FilesRoot);
        await File.WriteAllBytesAsync(Path.Combine(options.Value.FilesRoot, fileName), bytes, cancellationToken);

        await reportProgressAsync(100, cancellationToken);
        return fileName;
    }
}
