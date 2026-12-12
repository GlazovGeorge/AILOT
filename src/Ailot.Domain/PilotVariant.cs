namespace Ailot.Domain;

/// <summary>
/// A variant (group) of an A/B pilot: one version of the solution with its own KPI measurement and
/// sample size. The platform compares the variants by the measured KPI of the pilot.
/// </summary>
public sealed class PilotVariant
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 40;

    /// <summary>Width of the <c>Description</c> column.</summary>
    public const int DescriptionMaxLength = 300;

    private PilotVariant()
    {
    }

    /// <summary>Creates a measured variant of the pilot.</summary>
    public PilotVariant(
        Guid pilotId,
        string name,
        string description,
        decimal kpiValue,
        int sampleSize,
        DateTime createdAtUtc)
    {
        if (pilotId == Guid.Empty)
        {
            throw new ArgumentException("Variant must belong to a pilot.", nameof(pilotId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Variant name cannot be empty.", nameof(name));
        }

        if (name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Variant name cannot be longer than {NameMaxLength} characters.", nameof(name));
        }

        if (description.Length > DescriptionMaxLength)
        {
            throw new ArgumentException($"Variant description cannot be longer than {DescriptionMaxLength} characters.", nameof(description));
        }

        if (kpiValue < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(kpiValue), "Variant KPI value cannot be negative.");
        }

        if (sampleSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleSize), "Variant sample size cannot be negative.");
        }

        Id = Guid.NewGuid();
        PilotId = pilotId;
        Name = name.Trim();
        Description = description.Trim();
        KpiValue = kpiValue;
        SampleSize = sampleSize;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Pilot the variant belongs to.</summary>
    public Guid PilotId { get; private set; }

    /// <summary>Short name of the variant: A, B, demo, control.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>What differs in this variant.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Measured KPI value of the variant.</summary>
    public decimal KpiValue { get; private set; }

    /// <summary>How many cases the KPI value is measured on.</summary>
    public int SampleSize { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Records a new measurement of the variant.</summary>
    public void UpdateMeasurement(decimal kpiValue, int sampleSize, DateTime updatedAtUtc)
    {
        if (kpiValue < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(kpiValue), "Variant KPI value cannot be negative.");
        }

        if (sampleSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleSize), "Variant sample size cannot be negative.");
        }

        KpiValue = kpiValue;
        SampleSize = sampleSize;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>
    /// Returns the variant with the best KPI for the agreed comparison direction, or <c>null</c> when
    /// there are no variants.
    /// </summary>
    public static PilotVariant? Best(IReadOnlyList<PilotVariant> variants, KpiDirection direction) =>
        variants.Count == 0
            ? null
            : direction == KpiDirection.AtMost
                ? variants.OrderBy(variant => variant.KpiValue).First()
                : variants.OrderByDescending(variant => variant.KpiValue).First();
}
