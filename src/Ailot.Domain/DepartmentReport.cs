namespace Ailot.Domain;

/// <summary>A report collected in a buyer's private department journal.</summary>
public sealed class DepartmentReport
{
    public int Id { get; private set; }
    public string UserId { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string Period { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}
