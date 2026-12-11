namespace Ailot.Application;

/// <summary>A pilot row in the executor cabinet.</summary>
public sealed record PilotListItem(Guid Id, string Title, string Kpi, string Status);

/// <summary>A pilot card in the executor cabinet.</summary>
public sealed record PilotDetails(Guid Id, string Title, string Kpi, string Status, DateTime CreatedAtUtc);

/// <summary>A confirmed case row in the executor cabinet.</summary>
public sealed record CaseListItem(Guid Id, string Title, string Result, string Term);

/// <summary>A pilot row in the owner console: all executors, not just the signed-in one.</summary>
public sealed record ConsolePilotItem(Guid Id, string Title, string Kpi, string Status, string ExecutorUserId);

/// <summary>A confirmed case row in the owner console: all executors.</summary>
public sealed record ConsoleCaseItem(Guid Id, string Title, string Result, string Term, string ExecutorUserId);

/// <summary>Read model of pilots and confirmed cases: per executor and for the owner console.</summary>
public interface IPilotQueries
{
    /// <summary>Pilots of the executor, freshest first.</summary>
    Task<IReadOnlyList<PilotListItem>> ListAsync(string executorUserId, CancellationToken cancellationToken = default);

    /// <summary>A pilot of the executor, or <c>null</c> when it does not exist or belongs to someone else.</summary>
    Task<PilotDetails?> GetAsync(string executorUserId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Confirmed cases of the executor, freshest first.</summary>
    Task<IReadOnlyList<CaseListItem>> ListCasesAsync(string executorUserId, CancellationToken cancellationToken = default);

    /// <summary>All pilots of the plaza, freshest first — for the owner console.</summary>
    Task<IReadOnlyList<ConsolePilotItem>> ListAllAsync(CancellationToken cancellationToken = default);

    /// <summary>All confirmed cases of the plaza, freshest first — for the owner console.</summary>
    Task<IReadOnlyList<ConsoleCaseItem>> ListAllCasesAsync(CancellationToken cancellationToken = default);
}
