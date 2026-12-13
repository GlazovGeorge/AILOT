namespace Ailot.Domain;

/// <summary>What a solution asks of the customer: a hard prerequisite or a soft recommendation.</summary>
public enum SolutionRequirementKind
{
    /// <summary>The customer must have it for the solution to work, e.g. "CRM Битрикс24".</summary>
    Requirement,

    /// <summary>The solution fits best in this case, e.g. "колл-центр от 10 операторов".</summary>
    Recommendation,
}

/// <summary>
/// One requirement or recommendation of a catalog solution: a short line shown to the customer on
/// the product card and maintained by the executor in the cabinet.
/// </summary>
public class SolutionRequirement
{
    private SolutionRequirement()
    {
    }

    public SolutionRequirement(Product product, SolutionRequirementKind kind, string text, int displayOrder)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Текст требования не может быть пустым.", nameof(text));
        }

        Product = product;
        Kind = kind;
        Text = text.Trim();
        DisplayOrder = displayOrder;
    }

    public int Id { get; private set; }

    public int ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public SolutionRequirementKind Kind { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public int DisplayOrder { get; private set; }
}
