using System.Globalization;
using System.Text.Json;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// «Выполненные заказы за период» — номер, дата, продавец, сумма; без имени, телефона и почты
/// покупателя — файл уходит за пределы консоли, персональные данные покупателя в нём лишние.
/// </summary>
internal sealed class CompletedOrdersReportJobHandler(MarketDbContext db, IOptions<JobFilesOptions> options) : IJobHandler
{
    public string Type => "completed-orders-report";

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
            .Where(o => o.Status == OrderStatus.Completed)
            .Where(o => o.CreatedAtUtc >= fromUtc && o.CreatedAtUtc < toUtcExclusive)
            .Where(o => parameters.SellerId == null || o.SellerId == parameters.SellerId)
            .OrderBy(o => o.CreatedAtUtc)
            .Select(o => new { o.Number, o.CreatedAtUtc, o.SellerId, o.TotalKopecks })
            .ToListAsync(cancellationToken);

        await reportProgressAsync(60, cancellationToken);

        var sellerIds = rows.Select(r => r.SellerId).Distinct().ToList();
        var sellerNames = await db.Sellers.AsNoTracking()
            .Where(s => sellerIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        string[] header = ["Номер", "Дата", "Продавец", "Сумма"];
        var csvRows = rows.Select(r => (IReadOnlyList<string>)
        [
            r.Number,
            r.CreatedAtUtc.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
            sellerNames.GetValueOrDefault(r.SellerId, "Продавец удалён"),
            ReportCsvWriter.Rubles(r.TotalKopecks),
        ]);

        var bytes = ReportCsvWriter.Write(header, csvRows);
        await reportProgressAsync(90, cancellationToken);

        var fileName = $"completed-orders-{parameters.DateFrom:yyyy-MM-dd}_{parameters.DateTo:yyyy-MM-dd}-{context.JobId}.csv";
        Directory.CreateDirectory(options.Value.FilesRoot);
        await File.WriteAllBytesAsync(Path.Combine(options.Value.FilesRoot, fileName), bytes, cancellationToken);

        await reportProgressAsync(100, cancellationToken);
        return fileName;
    }
}
