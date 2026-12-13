namespace Ailot.Application;

/// <summary>Read side of the problem catalog: areas and canonical problems for the executor path.</summary>
public interface IProblemCatalogQueries
{
    /// <summary>All areas ordered by display order.</summary>
    Task<IReadOnlyList<ProblemAreaItem>> GetAreasAsync(CancellationToken cancellationToken);

    /// <summary>Canonical problems, optionally only the active ones.</summary>
    Task<IReadOnlyList<ProblemTypeItem>> GetProblemsAsync(bool onlyActive, CancellationToken cancellationToken);
}

/// <summary>One business area of the catalog.</summary>
public sealed record ProblemAreaItem(int Id, string Name, int DisplayOrder);

/// <summary>One canonical problem with its area.</summary>
public sealed record ProblemTypeItem(
    int Id,
    string Key,
    string Name,
    string Description,
    IReadOnlyList<string> DefaultIndicators,
    int AreaId,
    string AreaName,
    bool IsActive);
