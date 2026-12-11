using System.Globalization;
using System.Text;
using Market.Application;
using Market.Domain;
using Market.Web.Pages.Cabinet.Orders;

namespace Market.Web.Pages.Console.Orders;

/// <summary>
/// Строит CSV-выгрузку заказов консоли и имя файла по применённым фильтрам. Формат вывода —
/// забота этого экрана, не бизнес-правило, поэтому построение текста не вынесено в Application.
/// </summary>
internal static class OrderCsvWriter
{
    private static readonly string[] Header =
        ["Номер", "Дата", "Продавец", "Покупатель", "Телефон", "Почта", "Позиций", "Сумма", "Статус", "Оформление"];

    /// <summary>
    /// Кодирует строки в CSV (запятая, кавычки по RFC 4180) с BOM — без него Excel по умолчанию
    /// показывает кириллицу как «кракозябры», приняв UTF-8 за Windows-1251.
    /// </summary>
    public static byte[] Write(IReadOnlyList<OrderExportRow> rows)
    {
        var text = new StringBuilder();
        AppendRow(text, Header);
        foreach (var row in rows)
        {
            AppendRow(text,
            [
                row.Number,
                row.CreatedAtUtc.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                row.SellerName,
                row.CustomerName,
                row.CustomerPhone,
                row.CustomerEmail,
                row.LineCount.ToString(CultureInfo.InvariantCulture),
                (row.TotalKopecks / 100m).ToString("0.00", CultureInfo.InvariantCulture),
                OrderStatusDisplay.Name(row.Status),
                row.CheckoutReference.ToString(),
            ]);
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(text.ToString());
        var result = new byte[preamble.Length + body.Length];
        preamble.CopyTo(result, 0);
        body.CopyTo(result, preamble.Length);
        return result;
    }

    /// <summary>Имя файла несёт применённые фильтры — открыв файл позже, видно, что в нём отобрано.</summary>
    public static string BuildFileName(
        string? number, DateOnly? dateFrom, DateOnly? dateTo, OrderStatus? status, int? sellerId)
    {
        var parts = new List<string> { "orders" };
        if (!string.IsNullOrWhiteSpace(number))
        {
            parts.Add("nomer-" + Sanitize(number));
        }

        if (dateFrom is not null || dateTo is not null)
        {
            parts.Add((dateFrom?.ToString("yyyy-MM-dd") ?? "") + "_" + (dateTo?.ToString("yyyy-MM-dd") ?? ""));
        }

        if (status is not null)
        {
            parts.Add(status.Value.ToString().ToLowerInvariant());
        }

        if (sellerId is not null)
        {
            parts.Add("seller-" + sellerId.Value.ToString(CultureInfo.InvariantCulture));
        }

        return string.Join("_", parts) + ".csv";
    }

    private static string Sanitize(string value) =>
        new(value.Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());

    private static void AppendRow(StringBuilder text, IReadOnlyList<string> fields)
    {
        for (var i = 0; i < fields.Count; i++)
        {
            if (i > 0)
            {
                text.Append(',');
            }

            text.Append(Escape(fields[i]));
        }

        text.Append("\r\n");
    }

    private static string Escape(string field)
    {
        if (field.IndexOfAny([',', '"', '\r', '\n']) < 0)
        {
            return field;
        }

        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }
}
