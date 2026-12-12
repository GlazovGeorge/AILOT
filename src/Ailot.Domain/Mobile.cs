namespace Ailot.Domain;

/// <summary>Push subscription of the installed PWA.</summary>
public sealed class PwaPushSubscription
{
    /// <summary>Width of the <c>Endpoint</c> column.</summary>
    public const int EndpointMaxLength = 500;

    /// <summary>Width of the <c>Topics</c> column.</summary>
    public const int TopicsMaxLength = 300;

    private PwaPushSubscription()
    {
    }

    /// <summary>Creates the active push subscription.</summary>
    public PwaPushSubscription(string endpoint, string topics, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(endpoint) || endpoint.Length > EndpointMaxLength)
        {
            throw new ArgumentException($"Push endpoint must be 1..{EndpointMaxLength} characters.", nameof(endpoint));
        }

        if (string.IsNullOrWhiteSpace(topics) || topics.Length > TopicsMaxLength)
        {
            throw new ArgumentException($"Push topics must be 1..{TopicsMaxLength} characters.", nameof(topics));
        }

        Id = Guid.NewGuid();
        Endpoint = endpoint.Trim();
        Topics = topics.Trim();
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Endpoint of the subscription.</summary>
    public string Endpoint { get; private set; } = string.Empty;

    /// <summary>Topics of the subscription.</summary>
    public string Topics { get; private set; } = string.Empty;

    /// <summary>True while the subscription is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Cancels the subscription.</summary>
    public void Cancel() => IsActive = false;

    /// <summary>Restores the subscription.</summary>
    public void Restore() => IsActive = true;
}

/// <summary>Push message sent to the PWA subscription.</summary>
public sealed class PwaPushMessage
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Body</c> column.</summary>
    public const int BodyMaxLength = 1000;

    private PwaPushMessage()
    {
    }

    /// <summary>Records the push message.</summary>
    public PwaPushMessage(Guid subscriptionId, string title, string body, DateTime createdAtUtc)
    {
        if (subscriptionId == Guid.Empty)
        {
            throw new ArgumentException("Push must reference a subscription.", nameof(subscriptionId));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Push title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (body.Length > BodyMaxLength)
        {
            throw new ArgumentException($"Push body cannot be longer than {BodyMaxLength} characters.", nameof(body));
        }

        Id = Guid.NewGuid();
        SubscriptionId = subscriptionId;
        Title = title.Trim();
        Body = body.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Subscription of the push.</summary>
    public Guid SubscriptionId { get; private set; }

    /// <summary>Title of the push.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Body of the push.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
