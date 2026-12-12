namespace Ailot.Infrastructure.Identification;

/// <summary>
/// Limits of the identification step, configuration section <c>Analysis</c>: how long the step may take,
/// how many result pages it reads and how many search results it takes per query. Settings, not
/// constants: the limits depend on the installation and on the owner's search plan.
/// </summary>
public sealed class IdentificationOptions
{
    /// <summary>Time budget of the whole identification step, in seconds.</summary>
    public int IdentificationTimeoutSeconds { get; set; } = 25;

    /// <summary>How many search result pages are read for one identification.</summary>
    public int IdentificationMaxPages { get; set; } = 3;

    /// <summary>How many search results are taken per query.</summary>
    public int IdentificationMaxSearchResults { get; set; } = 5;
}
