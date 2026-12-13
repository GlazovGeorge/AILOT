namespace Ailot.Domain;

/// <summary>
/// A canonical business problem of the catalog dictionary: the key, the canonical wording and the
/// indicators a solution is expected to improve. The executor's free text is classified against
/// these entries; the catalog stores a solution as a set of such "problem → result" links, not as
/// an abstract product description.
/// </summary>
public class ProblemType
{
    private ProblemType()
    {
    }

    public ProblemType(
        ProblemArea area,
        string key,
        string name,
        string description,
        IReadOnlyList<string> defaultIndicators,
        bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Area = area;
        Key = key.Trim();
        Name = name.Trim();
        Description = description.Trim();
        DefaultIndicators = defaultIndicators
            .Select(indicator => indicator.Trim())
            .Where(indicator => indicator.Length > 0)
            .ToList();
        IsActive = isActive;
    }

    public int Id { get; private set; }

    public int ProblemAreaId { get; private set; }

    public ProblemArea Area { get; private set; } = null!;

    /// <summary>Stable machine key of the problem, e.g. <c>manual-order-entry</c>.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>Canonical short title of the problem.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Canonical wording: what hurts and why, phrased for the catalog.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Indicators a solution for this problem is expected to improve.</summary>
    public List<string> DefaultIndicators { get; private set; } = [];

    public bool IsActive { get; private set; }
}
