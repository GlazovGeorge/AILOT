using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Executor API and webhooks: the API keys of the clients, the webhook subscriptions and the delivery log
/// of the events. The external calls are simulated: the payload is built and the delivery is recorded.
/// </summary>
public sealed class ApiModel(AilotDbContext db) : PageModel
{
    /// <summary>API clients of the platform.</summary>
    public IReadOnlyList<ApiClient> Clients { get; private set; } = [];

    /// <summary>Webhook subscriptions with the client name.</summary>
    public IReadOnlyList<SubscriptionRow> Subscriptions { get; private set; } = [];

    /// <summary>Webhook deliveries with the subscription.</summary>
    public IReadOnlyList<DeliveryRow> Deliveries { get; private set; } = [];

    /// <summary>Name of a new client.</summary>
    [BindProperty]
    public string NewClientName { get; set; } = string.Empty;

    /// <summary>Company of a new client.</summary>
    [BindProperty]
    public string NewClientCompany { get; set; } = string.Empty;

    /// <summary>Url of a new webhook.</summary>
    [BindProperty]
    public string NewWebhookUrl { get; set; } = string.Empty;

    /// <summary>Events of a new webhook.</summary>
    [BindProperty]
    public string NewWebhookEvents { get; set; } = "lead.created, pilot.status_changed";

    /// <summary>Chosen client of the webhook form.</summary>
    [BindProperty]
    public string SelectedClientId { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Subscription with the client name.</summary>
    public sealed record SubscriptionRow(WebhookSubscription Subscription, string ClientName);

    /// <summary>Delivery with the subscription url.</summary>
    public sealed record DeliveryRow(WebhookDelivery Delivery, string Url);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Creates the API client with the key.</summary>
    public async Task<IActionResult> OnPostCreateClientAsync(CancellationToken cancellationToken)
    {
        try
        {
            db.ApiClients.Add(new ApiClient(NewClientName, NewClientCompany, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "API-клиент создан: ключ выпущен (показывается маскированно).";
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Creates the webhook subscription.</summary>
    public async Task<IActionResult> OnPostCreateWebhookAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedClientId, out var clientId))
        {
            await LoadAsync(cancellationToken);
            Error = "Выберите API-клиента.";
            return Page();
        }

        try
        {
            db.WebhookSubscriptions.Add(new WebhookSubscription(clientId, NewWebhookUrl, NewWebhookEvents, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Вебхук подписан: события будут уходить на указанный https-адрес (доставка демонстрационная).";
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Sends the test event to the webhook: the payload is built from the latest pilot.</summary>
    public async Task<IActionResult> OnPostSendEventAsync(Guid subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await db.WebhookSubscriptions.FirstOrDefaultAsync(item => item.Id == subscriptionId, cancellationToken);
        if (subscription is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Вебхук не найден.";
            return Page();
        }

        var pilot = await db.Pilots
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var eventName = "pilot.status_changed";
        var pilotTitle = (pilot?.Title ?? "пилот не найден").Replace("\"", "'", StringComparison.Ordinal);
        var payload = "{\"event\":\"" + eventName + "\",\"pilot\":\"" + pilotTitle + "\",\"status\":\"" + (pilot?.Status.ToString() ?? "None") + "\"}";
        db.WebhookDeliveries.Add(new WebhookDelivery(
            subscription.Id,
            eventName,
            payload,
            "доставлено (демо)",
            DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Message = "Событие отправлено: payload собран из последнего пилота и записан в журнал доставок.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Clients = await db.ApiClients
            .OrderByDescending(client => client.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var subscriptions = await db.WebhookSubscriptions
            .OrderByDescending(subscription => subscription.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        Subscriptions = subscriptions
            .Select(subscription => new SubscriptionRow(
                subscription,
                Clients.FirstOrDefault(client => client.Id == subscription.ClientId)?.Name ?? "клиент"))
            .ToList();
        var deliveries = await db.WebhookDeliveries
            .OrderByDescending(delivery => delivery.CreatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        Deliveries = deliveries
            .Select(delivery => new DeliveryRow(
                delivery,
                subscriptions.FirstOrDefault(subscription => subscription.Id == delivery.SubscriptionId)?.Url ?? "вебхук"))
            .ToList();
    }
}
