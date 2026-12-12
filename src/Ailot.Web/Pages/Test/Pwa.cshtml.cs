using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// PWA readiness of the platform: the manifest, the service worker, the installation and the offline
/// cache of the key screens, with the push subscriptions and the test push messages.
/// </summary>
public sealed class PwaModel(AilotDbContext db) : PageModel
{
    /// <summary>Push subscriptions of the PWA.</summary>
    public IReadOnlyList<PwaPushSubscription> Subscriptions { get; private set; } = [];

    /// <summary>Push messages with the endpoint.</summary>
    public IReadOnlyList<PushRow> Pushes { get; private set; } = [];

    /// <summary>Topics of a new subscription.</summary>
    [BindProperty]
    public string NewTopics { get; set; } = "pilot-status, documents";

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Push message with the subscription endpoint.</summary>
    public sealed record PushRow(PwaPushMessage Push, string Endpoint);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Subscribes the device to the push notifications.</summary>
    public async Task<IActionResult> OnPostSubscribeAsync(CancellationToken cancellationToken)
    {
        try
        {
            var endpoint = $"/pwa/push/{Guid.NewGuid():N}";
            db.PwaPushSubscriptions.Add(new PwaPushSubscription(endpoint, NewTopics, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Устройство подписано на push: уведомления о статусе пилота и документах (демо).";
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Cancels the push subscription.</summary>
    public async Task<IActionResult> OnPostCancelAsync(Guid subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await db.PwaPushSubscriptions.FirstOrDefaultAsync(item => item.Id == subscriptionId, cancellationToken);
        if (subscription is not null)
        {
            subscription.Cancel();
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pwa");
    }

    /// <summary>Sends the test push to the subscription.</summary>
    public async Task<IActionResult> OnPostSendAsync(Guid subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await db.PwaPushSubscriptions.FirstOrDefaultAsync(item => item.Id == subscriptionId, cancellationToken);
        if (subscription is null || !subscription.IsActive)
        {
            await LoadAsync(cancellationToken);
            Error = "Подписка не найдена или отключена.";
            return Page();
        }

        var pilot = await db.Pilots
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        db.PwaPushMessages.Add(new PwaPushMessage(
            subscription.Id,
            "Статус пилота",
            pilot is null ? "Пилот пока не создан." : $"«{pilot.Title}»: {pilot.Status}.",
            DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Message = "Тестовый push отправлен: запись добавлена в журнал уведомлений.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Subscriptions = await db.PwaPushSubscriptions
            .OrderByDescending(subscription => subscription.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var pushes = await db.PwaPushMessages
            .OrderByDescending(message => message.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);
        Pushes = pushes
            .Select(message => new PushRow(
                message,
                Subscriptions.FirstOrDefault(subscription => subscription.Id == message.SubscriptionId)?.Endpoint ?? "подписка удалена"))
            .ToList();
    }
}
