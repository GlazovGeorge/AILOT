using Ailot.Domain;

namespace Ailot.Application;

/// <summary>Read side of the solution requirements and recommendations.</summary>
public interface IProductRequirementQueries
{
    /// <summary>Rows of one product in display order.</summary>
    Task<IReadOnlyList<SolutionRequirementItem>> GetForProductAsync(
        int productId, CancellationToken cancellationToken);
}

/// <summary>Write side: the executor replaces the whole set in one call.</summary>
public interface IProductRequirementsService
{
    /// <summary>Replaces the rows of the product; empty texts are rejected before any change.</summary>
    Task SetRequirementsAsync(
        int productId, IReadOnlyList<SolutionRequirementDraft> drafts, CancellationToken cancellationToken);
}

/// <summary>One row for the screens.</summary>
public sealed record SolutionRequirementItem(int Id, SolutionRequirementKind Kind, string Text);

/// <summary>One row of the executor's form.</summary>
public sealed record SolutionRequirementDraft(SolutionRequirementKind Kind, string Text);
