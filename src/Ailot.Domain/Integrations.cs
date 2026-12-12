namespace Ailot.Domain;

/// <summary>Client of the executor API with the API key of the platform.</summary>
public sealed class ApiClient
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Company</c> column.</summary>
    public const int CompanyMaxLength = 200;

    /// <summary>Width of the <c>ApiKey</c> column.</summary>
    public const int ApiKeyMaxLength = 80;

    private ApiClient()
    {
    }

    /// <summary>Creates the API client with the generated key.</summary>
    public ApiClient(string name, string company, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"API client name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(company) || company.Length > CompanyMaxLength)
        {
            throw new ArgumentException($"API client company must be 1..{CompanyMaxLength} characters.", nameof(company));
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Company = company.Trim();
        ApiKey = "ail_" + Guid.NewGuid().ToString("N");
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the API client.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Company of the API client.</summary>
    public string Company { get; private set; } = string.Empty;

    /// <summary>API key of the client.</summary>
    public string ApiKey { get; private set; } = string.Empty;

    /// <summary>True while the key is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Rotates the API key of the client.</summary>
    public void RotateKey() => ApiKey = "ail_" + Guid.NewGuid().ToString("N");

    /// <summary>Masked key for the screen.</summary>
    public string MaskedKey => ApiKey.Length <= 8 ? ApiKey : ApiKey[..8] + "…" + ApiKey[^4..];
}

/// <summary>Webhook subscription of the API client to the platform events.</summary>
public sealed class WebhookSubscription
{
    /// <summary>Width of the <c>Url</c> column.</summary>
    public const int UrlMaxLength = 500;

    /// <summary>Width of the <c>Events</c> column.</summary>
    public const int EventsMaxLength = 300;

    private WebhookSubscription()
    {
    }

    /// <summary>Subscribes the client to the events.</summary>
    public WebhookSubscription(Guid clientId, string url, string events, DateTime createdAtUtc)
    {
        if (clientId == Guid.Empty)
        {
            throw new ArgumentException("Webhook must reference a client.", nameof(clientId));
        }

        if (string.IsNullOrWhiteSpace(url) || url.Length > UrlMaxLength || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Webhook url must be https and 1..{UrlMaxLength} characters.", nameof(url));
        }

        if (string.IsNullOrWhiteSpace(events) || events.Length > EventsMaxLength)
        {
            throw new ArgumentException($"Webhook events must be 1..{EventsMaxLength} characters.", nameof(events));
        }

        Id = Guid.NewGuid();
        ClientId = clientId;
        Url = url.Trim();
        Events = events.Trim();
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Client of the subscription.</summary>
    public Guid ClientId { get; private set; }

    /// <summary>Url of the webhook.</summary>
    public string Url { get; private set; } = string.Empty;

    /// <summary>Events of the subscription, comma separated.</summary>
    public string Events { get; private set; } = string.Empty;

    /// <summary>True while the subscription is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Delivery of the webhook event to the external system.</summary>
public sealed class WebhookDelivery
{
    /// <summary>Width of the <c>Event</c> column.</summary>
    public const int EventMaxLength = 100;

    /// <summary>Width of the <c>Payload</c> column.</summary>
    public const int PayloadMaxLength = 4000;

    /// <summary>Width of the <c>Status</c> column.</summary>
    public const int StatusMaxLength = 40;

    private WebhookDelivery()
    {
    }

    /// <summary>Records the webhook delivery.</summary>
    public WebhookDelivery(Guid subscriptionId, string eventName, string payload, string status, DateTime createdAtUtc)
    {
        if (subscriptionId == Guid.Empty)
        {
            throw new ArgumentException("Delivery must reference a subscription.", nameof(subscriptionId));
        }

        if (string.IsNullOrWhiteSpace(eventName) || eventName.Length > EventMaxLength)
        {
            throw new ArgumentException($"Delivery event must be 1..{EventMaxLength} characters.", nameof(eventName));
        }

        if (payload.Length > PayloadMaxLength)
        {
            throw new ArgumentException($"Delivery payload cannot be longer than {PayloadMaxLength} characters.", nameof(payload));
        }

        if (string.IsNullOrWhiteSpace(status) || status.Length > StatusMaxLength)
        {
            throw new ArgumentException($"Delivery status must be 1..{StatusMaxLength} characters.", nameof(status));
        }

        Id = Guid.NewGuid();
        SubscriptionId = subscriptionId;
        EventName = eventName.Trim();
        Payload = payload;
        Status = status.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Subscription of the delivery.</summary>
    public Guid SubscriptionId { get; private set; }

    /// <summary>Event of the delivery.</summary>
    public string EventName { get; private set; } = string.Empty;

    /// <summary>Json payload of the delivery.</summary>
    public string Payload { get; private set; } = string.Empty;

    /// <summary>Status of the delivery.</summary>
    public string Status { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>CRM provider of the integration.</summary>
public enum CrmProvider
{
    /// <summary>Битрикс24.</summary>
    Bitrix24,

    /// <summary>amoCRM.</summary>
    AmoCrm,

    /// <summary>1С.</summary>
    OneC,
}

/// <summary>State of the CRM connection.</summary>
public enum CrmConnectionStatus
{
    /// <summary>Отключено.</summary>
    Disconnected,

    /// <summary>Подключено.</summary>
    Connected,
}

/// <summary>Connection of the platform to the CRM of the executor or the customer.</summary>
public sealed class CrmConnection
{
    /// <summary>Width of the <c>DisplayName</c> column.</summary>
    public const int DisplayNameMaxLength = 200;

    private CrmConnection()
    {
    }

    /// <summary>Creates the CRM connector.</summary>
    public CrmConnection(CrmProvider provider, string displayName, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > DisplayNameMaxLength)
        {
            throw new ArgumentException($"CRM display name must be 1..{DisplayNameMaxLength} characters.", nameof(displayName));
        }

        Id = Guid.NewGuid();
        Provider = provider;
        DisplayName = displayName.Trim();
        Status = CrmConnectionStatus.Disconnected;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Provider of the connection.</summary>
    public CrmProvider Provider { get; private set; }

    /// <summary>Display name of the connection.</summary>
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>State of the connection.</summary>
    public CrmConnectionStatus Status { get; private set; }

    /// <summary>Moment of the last successful sync, UTC.</summary>
    public DateTime? LastSyncAtUtc { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Connects the CRM.</summary>
    public void Connect(DateTime updatedAtUtc)
    {
        Status = CrmConnectionStatus.Connected;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Disconnects the CRM.</summary>
    public void Disconnect(DateTime updatedAtUtc)
    {
        Status = CrmConnectionStatus.Disconnected;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Marks the successful sync.</summary>
    public void MarkSynced(DateTime updatedAtUtc)
    {
        LastSyncAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of the provider.</summary>
    public static string ProviderLabel(CrmProvider provider) => provider switch
    {
        CrmProvider.AmoCrm => "amoCRM",
        CrmProvider.OneC => "1С",
        _ => "Битрикс24",
    };

    /// <summary>Human label of the status.</summary>
    public static string StatusLabel(CrmConnectionStatus status) => status == CrmConnectionStatus.Connected ? "подключено" : "отключено";
}

/// <summary>Log entry of the CRM synchronization.</summary>
public sealed class CrmSyncLog
{
    /// <summary>Width of the <c>Summary</c> column.</summary>
    public const int SummaryMaxLength = 500;

    private CrmSyncLog()
    {
    }

    /// <summary>Records the synchronization result.</summary>
    public CrmSyncLog(Guid connectionId, string summary, int items, DateTime createdAtUtc)
    {
        if (connectionId == Guid.Empty)
        {
            throw new ArgumentException("Sync log must reference a connection.", nameof(connectionId));
        }

        if (string.IsNullOrWhiteSpace(summary) || summary.Length > SummaryMaxLength)
        {
            throw new ArgumentException($"Sync summary must be 1..{SummaryMaxLength} characters.", nameof(summary));
        }

        if (items < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(items), "Sync items cannot be negative.");
        }

        Id = Guid.NewGuid();
        ConnectionId = connectionId;
        Summary = summary.Trim();
        Items = items;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Connection of the log.</summary>
    public Guid ConnectionId { get; private set; }

    /// <summary>Summary of the sync.</summary>
    public string Summary { get; private set; } = string.Empty;

    /// <summary>Number of the synchronized items.</summary>
    public int Items { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
