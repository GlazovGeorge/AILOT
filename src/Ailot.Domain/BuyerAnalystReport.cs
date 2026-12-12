namespace Ailot.Domain;

/// <summary>Preliminary analyst report; a pending guest report becomes private to one buyer.</summary>
public sealed class BuyerAnalystReport
{
    public Guid Id { get; init; }
    public string? UserId { get; set; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? PendingExpiresAtUtc { get; set; }
    public string ReportJson { get; init; } = string.Empty;
}
