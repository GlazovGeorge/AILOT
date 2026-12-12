using System.Globalization;
using System.Net;
using System.Text;
using Ailot.Domain;

namespace Ailot.Web.Formatting;

/// <summary>
/// Builds the printable HTML of a pilot document (invoice, act, contract, NDA) from the deal data.
/// The document is a demo one: the platform has no legal entity and no provider connected yet, so the
/// page says it honestly instead of pretending to be a fiscal document.
/// </summary>
public static class PilotDocumentHtml
{
    /// <summary>Renders the complete HTML page of the document.</summary>
    public static string Render(
        PilotDocument document,
        Pilot pilot,
        Escrow? escrow,
        string customerName,
        string executorName,
        string operatorName,
        string operatorInn,
        string edoProviderName,
        DateTime nowUtc)
    {
        var title = Title(document.Kind);
        var issued = (document.IssuedAtUtc ?? document.CreatedAtUtc).ToLocalTime();
        var amount = document.AmountKopecks / 100m;
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\">");
        html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.Append($"<title>{E(document.Number)}</title>");
        html.Append("<style>");
        html.Append("body{font-family:Georgia,'Times New Roman',serif;color:#1d1d1b;margin:0;background:#f4f3ef}");
        html.Append(".sheet{max-width:760px;margin:24px auto;background:#fff;padding:40px 48px;box-shadow:0 2px 18px rgba(0,0,0,.08)}");
        html.Append("h1{font-size:22px;margin:0 0 4px} .muted{color:#6b6b63;font-size:12px} ");
        html.Append("table{width:100%;border-collapse:collapse;margin:18px 0;font-size:14px}");
        html.Append("th,td{border:1px solid #c9c7c0;padding:8px 10px;text-align:left;vertical-align:top}");
        html.Append("th{background:#eef3ef} .num{text-align:right;white-space:nowrap}");
        html.Append(".total{font-size:16px;font-weight:700}");
        html.Append(".sign{display:flex;gap:40px;margin-top:36px;font-size:14px} .sign div{flex:1}");
        html.Append(".line{border-bottom:1px solid #1d1d1b;height:26px;margin-top:24px}");
        html.Append(".demo{margin-top:26px;padding:10px 12px;border:1px dashed #9a9a90;font-size:11px;color:#6b6b63}");
        html.Append(".stamp{color:#0e8a5f;font-size:12px;font-weight:700}");
        html.Append("@media print{body{background:#fff}.sheet{box-shadow:none;margin:0;padding:0}.no-print{display:none}}");
        html.Append("</style></head><body><div class=\"sheet\">");
        html.Append($"<div class=\"muted\">{E(operatorName)} · демо-документ площадки</div>");
        html.Append($"<h1>{E(title)} № {E(document.Number)} от {issued:dd.MM.yyyy}</h1>");
        html.Append($"<div class=\"muted\">Версия {document.Version} · статус: {E(StatusLabel(document.Status))}</div>");

        html.Append("<table><tr><th>Исполнитель</th><td>");
        html.Append(E(executorName));
        html.Append("</td></tr><tr><th>Заказчик</th><td>");
        html.Append(E(customerName));
        html.Append("</td></tr><tr><th>Пилот</th><td>");
        html.Append(E(pilot.Title));
        html.Append("</td></tr><tr><th>Согласованный KPI</th><td>");
        html.Append(E(pilot.Kpi));
        html.Append("</td></tr></table>");

        html.Append("<table><tr><th>№</th><th>Наименование</th><th class=\"num\">Сумма</th></tr>");
        if (document.Kind == PilotDocumentKind.Invoice)
        {
            html.Append($"<tr><td>1</td><td>Пилот ИИ-решения «{E(pilot.Title)}»: доступ к решению и настройка под KPI заказчика</td>");
            html.Append($"<td class=\"num\">{Money(amount)}</td></tr>");
        }
        else if (document.Kind == PilotDocumentKind.Act)
        {
            html.Append($"<tr><td>1</td><td>Результаты пилота «{E(pilot.Title)}»: этапы {pilot.StagesDone} из {Pilot.StageCount}, KPI «{E(pilot.Kpi)}»</td>");
            html.Append($"<td class=\"num\">{Money(amount)}</td></tr>");
        }
        else
        {
            html.Append($"<tr><td>1</td><td>{E(title)} по пилоту «{E(pilot.Title)}»</td>");
            html.Append($"<td class=\"num\">{Money(amount)}</td></tr>");
        }

        html.Append("</table>");
        html.Append("<table><tr><th>Итого</th><td class=\"num total\">");
        html.Append(Money(amount));
        html.Append("</td></tr><tr><th>НДС</th><td class=\"num\">не облагается (демо-документ)</td></tr></table>");

        if (!string.IsNullOrWhiteSpace(document.Content))
        {
            html.Append("<h1 style=\"font-size:16px\">Условия</h1>");
            foreach (var line in document.Content.Split('\n'))
            {
                html.Append($"<p style=\"font-size:13px;margin:4px 0\">{E(line.Trim())}</p>");
            }
        }

        if (escrow is not null)
        {
            html.Append("<p class=\"muted\">Деньги пилота удерживаются платформой (эскроу) до подтверждения KPI обеими сторонами");
            html.Append(escrow.Status switch
            {
                EscrowStatus.Held => ": на удержании.",
                EscrowStatus.Paid => ": выплачены исполнителю.",
                EscrowStatus.Refunded => ": возвращены заказчику.",
                EscrowStatus.Dispute => ": спор рассматривает оператор.",
                _ => ".",
            });
            html.Append("</p>");
        }

        html.Append($"<p class=\"muted\">Электронный документооборот ({E(edoProviderName)}): ");
        html.Append(document.EdoStatus switch
        {
            PilotDocumentEdoStatus.Sent =>
                $"отправлен {document.EdoSentAtUtc?.ToLocalTime():dd.MM.yyyy HH:mm}, ждёт подписи второй стороны.",
            PilotDocumentEdoStatus.Delivered =>
                $"возвращён подписанным {document.EdoDeliveredAtUtc?.ToLocalTime():dd.MM.yyyy HH:mm}.",
            _ => "документ не отправлялся.",
        });
        html.Append("</p>");

        html.Append("<div class=\"sign\"><div>Заказчик<div class=\"line\"></div>");        html.Append(Signature(document.SignedCustomerAtUtc, document.CustomerSignatureCertificate));
        html.Append("</div><div>Исполнитель<div class=\"line\"></div>");
        html.Append(Signature(document.SignedExecutorAtUtc, document.ExecutorSignatureCertificate));
        html.Append("</div></div>");

        html.Append($"<div class=\"demo\">Демо-документ прототипа {E(operatorName)}: сформирован из данных сделки для проверки сценария. ");
        html.Append($"Юридическая сила не подтверждена, ИНН оператора {E(operatorInn)} — тестовый. ");
        html.Append($"Сформирован {nowUtc.ToLocalTime():dd.MM.yyyy HH:mm}.</div>");
        html.Append("<p class=\"no-print\" style=\"margin-top:18px\"><button onclick=\"window.print()\" style=\"padding:10px 18px;font-size:14px;cursor:pointer\">Печать / сохранить в PDF</button></p>");
        html.Append("</div></body></html>");
        return html.ToString();
    }

    /// <summary>File name of the downloaded document.</summary>
    public static string FileName(PilotDocument document) => document.Number + ".html";

    private static string Signature(DateTime? signedAtUtc, string? certificate) =>
        signedAtUtc is null
            ? "<div class=\"muted\">не подписан</div>"
            : $"<div class=\"stamp\">Подписан электронно {signedAtUtc.Value.ToLocalTime():dd.MM.yyyy HH:mm}"
              + (string.IsNullOrWhiteSpace(certificate) ? string.Empty : $" · сертификат {E(certificate)}")
              + "</div>";

    private static string Title(PilotDocumentKind kind) => kind switch
    {
        PilotDocumentKind.Invoice => "Счёт на оплату",
        PilotDocumentKind.Act => "Акт приёмки результатов пилота",
        PilotDocumentKind.Contract => "Договор пилота",
        PilotDocumentKind.Nda => "Соглашение о конфиденциальности",
        _ => "Документ",
    };

    private static string StatusLabel(PilotDocumentStatus status) => status switch
    {
        PilotDocumentStatus.Draft => "черновик",
        PilotDocumentStatus.Issued => "выставлен",
        PilotDocumentStatus.Signed => "подписан обеими сторонами",
        _ => string.Empty,
    };

    private static string Money(decimal amount) => amount.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";

    private static string E(string value) => WebUtility.HtmlEncode(value);
}
