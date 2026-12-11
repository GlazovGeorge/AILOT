namespace Ailot.Application;

/// <summary>
/// One preliminary business problem found in the open sources. Every problem carries the sources it
/// rests on: a problem without a source does not reach the result.
/// </summary>
/// <param name="Title">Short problem name for the visitor.</param>
/// <param name="Description">What the problem is and why it matters for this company.</param>
/// <param name="Evidence">What exactly in the sources shows the problem.</param>
/// <param name="SourceUrls">Source pages; a subset of the collected sources, checked by the application.</param>
/// <param name="Risk">Risk score, 1–5.</param>
/// <param name="Impact">Impact score, 1–5.</param>
/// <param name="SolutionDirection">Which kind of AI solution could address it.</param>
public sealed record BusinessProblem(
    string Title,
    string Description,
    string Evidence,
    IReadOnlyList<string> SourceUrls,
    int Risk,
    int Impact,
    string SolutionDirection);
