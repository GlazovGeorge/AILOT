namespace Ailot.Domain;

/// <summary>
/// A link of a catalog solution to one canonical problem: the wording of what the solution does for
/// that problem and the expected metrics. The catalog stores the solution as a set of such links —
/// "problem → result" — instead of an abstract product description.
/// </summary>
public class SolutionProblem
{
    private SolutionProblem()
    {
    }

    public SolutionProblem(
        Product product,
        ProblemType problem,
        string description,
        IReadOnlyList<ProblemMetric> metrics)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(problem);
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Описание решения для проблемы не может быть пустым.", nameof(description));
        }

        foreach (var metric in metrics)
        {
            if (string.IsNullOrWhiteSpace(metric.Indicator) || string.IsNullOrWhiteSpace(metric.Target))
            {
                throw new ArgumentException(
                    "У каждой метрики обязательны показатель и цель.", nameof(metrics));
            }
        }

        Product = product;
        Problem = problem;
        Description = description.Trim();
        Metrics = metrics.ToList();
    }

    public int Id { get; private set; }

    public int ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public int ProblemTypeId { get; private set; }

    public ProblemType Problem { get; private set; } = null!;

    /// <summary>What this solution does for the problem, in catalog wording.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Expected indicator improvements; empty until the executor fills the survey.</summary>
    public List<ProblemMetric> Metrics { get; private set; } = [];

    /// <summary>The card may be published only when every link has at least one metric.</summary>
    public bool HasMetrics => Metrics.Count > 0;
}
