namespace Ailot.Application;

/// <summary>A pilot row in the executor cabinet.</summary>
public sealed record PilotListItem(Guid Id, string Title, string Kpi, string Status);

/// <summary>A pilot card in the executor cabinet.</summary>
public sealed record PilotDetails(Guid Id, string Title, string Kpi, string Status, DateTime CreatedAtUtc);

/// <summary>A confirmed case row in the executor cabinet.</summary>
public sealed record CaseListItem(Guid Id, string Title, string Result, string Term);

/// <summary>Read model of pilots and confirmed cases for the executor cabinet.</summary>
public interface IPilotQueries
{
    /// <summary>Pilots of the executor, freshest first.</summary>
    Task<IReadOnlyList<PilotListItem>> ListAsync(string executorUserId, CancellationToken cancellationToken = default);

    /// <summary>A pilot of the executor, or <c>null</c> when it does not exist or belongs to someone else.</summary>
    Task<PilotDetails?> GetAsync(string executorUserId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Confirmed cases of the executor, freshest first.</summary>
    Task<IReadOnlyList<CaseListItem>> ListCasesAsync(string executorUserId, CancellationToken cancellationToken = default);
}
