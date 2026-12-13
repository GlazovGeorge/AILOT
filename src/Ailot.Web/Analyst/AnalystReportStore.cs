using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Ailot.Domain;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Ailot.Web.Pages;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Analyst;

/// <summary>Stores only reports a visitor explicitly elects to keep. Tokens are encrypted and authenticated.</summary>
public sealed class AnalystReportStore(AilotDbContext db, IDataProtectionProvider protection)
{
    private const string PendingCookie = "ailot-analyst-pending";
    private static readonly TimeSpan PendingLifetime = TimeSpan.FromDays(7);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private ITimeLimitedDataProtector ReportProtector => protection.CreateProtector("AILOT.Analyst.Report.v1").ToTimeLimitedDataProtector();
    private ITimeLimitedDataProtector ClaimProtector => protection.CreateProtector("AILOT.Analyst.Claim.v1").ToTimeLimitedDataProtector();

    public sealed record StoredReport(Guid Id, DateTime CreatedAtUtc, string Site, string Task, string Clarification, IndexModel.AnalysisResponse Analysis);

    public string Seal(IndexModel.AnalysisResponse analysis, string site, string task, string clarification) =>
        ReportProtector.Protect(JsonSerializer.Serialize(new StoredReport(Guid.NewGuid(), DateTime.UtcNow,
            site, task, clarification, analysis with { SaveToken = null }), JsonOptions), PendingLifetime);

    public async Task<bool> SaveAsync(HttpContext context, string token, CancellationToken cancellationToken)
    {
        StoredReport? report;
        try { report = JsonSerializer.Deserialize<StoredReport>(ReportProtector.Unprotect(token), JsonOptions); }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException) { return false; }
        if (report is null || report.Id == Guid.Empty) return false;

        var userId = context.User.IsInRole(IdentityRoles.Buyer) ? context.User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        if (context.User.Identity?.IsAuthenticated == true && userId is null) return false;
        var now = DateTime.UtcNow;

        var existing = await db.BuyerAnalystReports.AsNoTracking().SingleOrDefaultAsync(item => item.Id == report.Id, cancellationToken);
        if (existing is not null && existing.UserId is not null)
            return existing.UserId == userId;

        if (existing is null)
        {
            db.BuyerAnalystReports.Add(new BuyerAnalystReport
            {
                Id = report.Id, UserId = userId, CreatedAtUtc = report.CreatedAtUtc,
                PendingExpiresAtUtc = userId is null ? now.Add(PendingLifetime) : null,
                ReportJson = JsonSerializer.Serialize(report, JsonOptions),
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (userId is not null)
        {
            if (ReadPendingId(context) != report.Id) return false;
            return await ClaimAsync(context, userId, cancellationToken);
        }

        if (userId is null)
        {
            context.Response.Cookies.Append(PendingCookie, ClaimProtector.Protect(report.Id.ToString("D"), PendingLifetime), CookieOptions(context));
        }

        return true;
    }

    public bool HasPendingReport(HttpContext context) => ReadPendingId(context) is not null;

    /// <summary>Claims an unexpired guest result for the newly registered or signed-in buyer, exactly once.</summary>
    public async Task<bool> ClaimAsync(HttpContext context, string userId, CancellationToken cancellationToken)
    {
        if (ReadPendingId(context) is not { } id) return false;
        var now = DateTime.UtcNow;
        var claimed = await db.BuyerAnalystReports.Where(item => item.Id == id && item.UserId == null && item.PendingExpiresAtUtc > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.UserId, userId).SetProperty(item => item.PendingExpiresAtUtc, (DateTime?)null), cancellationToken);
        var deleteOptions = CookieOptions(context);
        deleteOptions.MaxAge = null;
        context.Response.Cookies.Delete(PendingCookie, deleteOptions);
        return claimed == 1;
    }

    public static StoredReport? Read(BuyerAnalystReport report)
    {
        try { return JsonSerializer.Deserialize<StoredReport>(report.ReportJson, JsonOptions); }
        catch (JsonException) { return null; }
    }

    private Guid? ReadPendingId(HttpContext context)
    {
        if (!context.Request.Cookies.TryGetValue(PendingCookie, out var token)) return null;
        try { return Guid.TryParse(ClaimProtector.Unprotect(token), out var id) ? id : null; }
        catch (Exception ex) when (ex is CryptographicException or FormatException) { return null; }
    }

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true, Secure = context.Request.IsHttps, SameSite = SameSiteMode.Lax,
        Path = "/", IsEssential = true, MaxAge = PendingLifetime,
    };
}
