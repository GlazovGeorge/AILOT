using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// CRM integrations of the platform: the Bitrix24, amoCRM and 1С connectors, the connection state and the
/// sync log. The lead goes to the CRM and the state of the connection returns to the cabinet; the calls are
/// simulated in the prototype.
/// </summary>
public sealed class CrmModel(AilotDbContext db) : PageModel
{
    /// <summary>CRM connectors with the sync logs.</summary>
    public IReadOnlyList<ConnectionRow> Connections { get; private set; } = [];

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Connection with the sync log.</summary>
    public sealed record ConnectionRow(CrmConnection Connection, IReadOnlyList<CrmSyncLog> Logs);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Connects the CRM.</summary>
    public async Task<IActionResult> OnPostConnectAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var connection = await db.CrmConnections.FirstOrDefaultAsync(item => item.Id == connectionId, cancellationToken);
        if (connection is not null)
        {
            connection.Connect(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            Message = $"CRM «{connection.DisplayName}» подключена: лиды будут уходить в CRM, статус вернётся в кабинет.";
        }

        return RedirectToPage("/Test/Crm");
    }

    /// <summary>Disconnects the CRM.</summary>
    public async Task<IActionResult> OnPostDisconnectAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var connection = await db.CrmConnections.FirstOrDefaultAsync(item => item.Id == connectionId, cancellationToken);
        if (connection is not null)
        {
            connection.Disconnect(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Crm");
    }

    /// <summary>Synchronizes the leads and the deal states with the CRM.</summary>
    public async Task<IActionResult> OnPostSyncAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var connection = await db.CrmConnections.FirstOrDefaultAsync(item => item.Id == connectionId, cancellationToken);
        if (connection is null)
        {
            return RedirectToPage("/Test/Crm");
        }

        if (connection.Status != CrmConnectionStatus.Connected)
        {
            await LoadAsync(cancellationToken);
            Error = "Сначала подключите CRM.";
            return Page();
        }

        var leads = await db.Leads.CountAsync(cancellationToken);
        var deals = await db.Escrows.CountAsync(cancellationToken);
        var summary = $"Передано {leads} лид(ов) в {CrmConnection.ProviderLabel(connection.Provider)}, получено {deals} статус(ов) сделок.";
        db.CrmSyncLogs.Add(new CrmSyncLog(connection.Id, summary, leads + deals, DateTime.UtcNow));
        connection.MarkSynced(DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        Message = summary;
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var connections = await db.CrmConnections
            .OrderBy(connection => connection.Provider)
            .ToListAsync(cancellationToken);
        var logs = await db.CrmSyncLogs
            .OrderByDescending(log => log.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        Connections = connections
            .Select(connection => new ConnectionRow(
                connection,
                logs.Where(log => log.ConnectionId == connection.Id).Take(5).ToList()))
            .ToList();
    }
}
