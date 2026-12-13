namespace Ailot.Domain;

/// <summary>
/// A business area problems belong to (sales, customer service, finance, documents, staff,
/// production and logistics). Areas group canonical problems so the executor's free text is
/// classified into an area first and a problem second.
/// </summary>
public class ProblemArea
{
    private ProblemArea()
    {
    }

    public ProblemArea(string name, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Area name is required.", nameof(name));
        }

        Name = name.Trim();
        DisplayOrder = displayOrder;
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int DisplayOrder { get; private set; }

    public List<ProblemType> Problems { get; private set; } = [];
}
