using System.Globalization;
using System.Text;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// Кодирует строки отчёта в CSV — точка с запятой (не запятая, как у выгрузки заказов консоли:
/// формат отчётов задан отдельно и совпадать с ней не обязан), кавычки по RFC 4128, BOM — без
/// него Excel по умолчанию принимает UTF-8 за Windows-1251 и показывает кириллицу «кракозябрами».
/// </summary>
internal static class ReportCsvWriter
{
    public static byte[] Write(IReadOnlyList<string> header, IEnumerable<IReadOnlyList<string>> rows)
    {
        var text = new StringBuilder();
        AppendRow(text, header);
        foreach (var row in rows)
        {
            AppendRow(text, row);
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(text.ToString());
        var result = new byte[preamble.Length + body.Length];
        preamble.CopyTo(result, 0);
        body.CopyTo(result, preamble.Length);
        return result;
    }

    /// <summary>Деньги в рублях с копейками — та же формула, что и у прочих отчётов площадки.</summary>
    public static string Rubles(long kopecks) => (kopecks / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    private static void AppendRow(StringBuilder text, IReadOnlyList<string> fields)
    {
        for (var i = 0; i < fields.Count; i++)
        {
            if (i > 0)
            {
                text.Append(';');
            }

            text.Append(Escape(fields[i]));
        }

        text.Append("\r\n");
    }

    private static string Escape(string field)
    {
        if (field.IndexOfAny([';', '"', '\r', '\n']) < 0)
        {
            return field;
        }

        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }
}
