using System.Net;
using System.Text;
using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Express audit of solutions: a paid service of the platform. The customer orders the audit by the
/// checklist of 152-ФЗ, access and leak questions, the operator runs it and the report is attached to
/// the solution. The checklist, the price and the evaluation are platform settings/demo logic.
/// </summary>
public sealed class AuditModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Audit with the name of its solution.</summary>
    public sealed record Item(SolutionAudit Audit, string ProductName);

    /// <summary>Audits of the platform, newest first.</summary>
    public IReadOnlyList<Item> Audits { get; private set; } = [];

    /// <summary>Solutions available for an audit.</summary>
    public IReadOnlyList<(int Id, string Name)> Products { get; private set; } = [];

    /// <summary>Price of the audit in kopecks, a platform setting.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Checklist questions of the audit, platform settings.</summary>
    public IReadOnlyList<string> Checklist { get; private set; } = [];

    /// <summary>Solution chosen for a new audit.</summary>
    [BindProperty]
    public string SelectedProductId { get; set; } = string.Empty;

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Orders the audit of the chosen solution.</summary>
    public async Task<IActionResult> OnPostOrderAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(SelectedProductId, out var productId))
        {
            return RedirectToPage();
        }

        var product = await db.Products.FirstOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product is null)
        {
            return RedirectToPage();
        }

        var active = await db.SolutionAudits.AnyAsync(
            audit => audit.ProductId == productId
                && (audit.Status == SolutionAuditStatus.Requested || audit.Status == SolutionAuditStatus.InProgress),
            cancellationToken);
        if (!active)
        {
            db.SolutionAudits.Add(new SolutionAudit(
                product.Id,
                product.SellerId,
                SolutionAuditChecklist.Price(configuration),
                DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>Takes the ordered audit into work.</summary>
    public async Task<IActionResult> OnPostStartAsync(Guid id, CancellationToken cancellationToken)
    {
        var audit = await db.SolutionAudits.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (audit is not null && audit.Status == SolutionAuditStatus.Requested)
        {
            audit.Start(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>Runs the checklist and completes the audit with its report.</summary>
    public async Task<IActionResult> OnPostCompleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var audit = await db.SolutionAudits.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (audit is not null && audit.Status == SolutionAuditStatus.InProgress)
        {
            var product = await db.Products.FirstOrDefaultAsync(item => item.Id == audit.ProductId, cancellationToken);
            var productName = product?.Name ?? $"Решение #{audit.ProductId}";
            var now = DateTime.UtcNow;
            var evaluation = SolutionAuditChecklist.Evaluate(configuration, audit.ProductId, productName, now);
            audit.Complete(evaluation.ScorePercent, evaluation.Findings, evaluation.Report, now);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>Downloads the audit report as a printable HTML document.</summary>
    public async Task<IActionResult> OnGetReportAsync(Guid id, CancellationToken cancellationToken)
    {
        var audit = await db.SolutionAudits.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (audit is null || audit.Status != SolutionAuditStatus.Completed)
        {
            return NotFound();
        }

        var product = await db.Products.FirstOrDefaultAsync(item => item.Id == audit.ProductId, cancellationToken);
        var productName = product?.Name ?? $"Решение #{audit.ProductId}";
        var html = BuildReportHtml(audit, productName);
        return File(Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", $"audit-{audit.ProductId}.html");
    }

    /// <summary>Human label of an audit state.</summary>
    public static string StatusLabel(SolutionAuditStatus status) => SolutionAudit.StatusLabel(status);

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        PriceKopecks = SolutionAuditChecklist.Price(configuration);
        Checklist = SolutionAuditChecklist.Read(configuration);
        Products = await db.Products
            .OrderBy(product => product.Name)
            .Take(60)
            .Select(product => new ValueTuple<int, string>(product.Id, product.Name))
            .ToListAsync(cancellationToken);

        var audits = await db.SolutionAudits
            .OrderByDescending(audit => audit.OrderedAtUtc)
            .Take(30)
            .ToListAsync(cancellationToken);
        var ids = audits.Select(audit => audit.ProductId).Distinct().ToList();
        var names = await db.Products
            .Where(product => ids.Contains(product.Id))
            .Select(product => new ValueTuple<int, string>(product.Id, product.Name))
            .ToListAsync(cancellationToken);
        var byId = names.ToDictionary(item => item.Item1, item => item.Item2);
        Audits = audits
            .Select(audit => new Item(audit, byId.GetValueOrDefault(audit.ProductId, $"Решение #{audit.ProductId}")))
            .ToList();
    }

    private static string BuildReportHtml(SolutionAudit audit, string productName)
    {
        var findings = WebUtility.HtmlEncode(audit.Findings ?? string.Empty).Replace("\n", "<br>");
        var report = WebUtility.HtmlEncode(audit.Report ?? string.Empty);
        return "<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>Отчёт аудита</title>"
            + "<style>body{font-family:Georgia,serif;max-width:720px;margin:32px auto;padding:0 24px;color:#1d1d1b}"
            + "h1{font-size:22px} .muted{color:#6b6b63;font-size:12px} .box{border:1px dashed #9a9a90;padding:12px;font-size:12px;color:#6b6b63;margin-top:24px}</style>"
            + "</head><body>"
            + "<div class=\"muted\">AILOT · экспресс-аудит решения</div>"
            + $"<h1>Отчёт аудита: {WebUtility.HtmlEncode(productName)}</h1>"
            + $"<p>Оценка: <strong>{audit.ScorePercent}%</strong> · завершён {audit.CompletedAtUtc?.ToLocalTime():dd.MM.yyyy HH:mm} · цена {audit.PriceKopecks / 100m:N0} ₽</p>"
            + $"<p><strong>Вывод.</strong> {report}</p>"
            + $"<h2 style=\"font-size:16px\">Чек-лист</h2><p style=\"font-size:14px;line-height:1.6\">{findings}</p>"
            + "<div class=\"box\">Демонстрационный аудит прототипа: чек-лист платформы, внешние сканеры и пентест не подключались. "
            + "Юридическая сила отчёта не подтверждена.</div>"
            + "</body></html>";
    }
}
