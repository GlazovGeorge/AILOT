namespace Ailot.Domain;

/// <summary>
/// Numbering of pilot documents: the platform keeps its own numbers, unique per kind and year.
/// The prefix is a setting; the format is fixed so numbers stay sortable.
/// </summary>
public static class PilotDocumentNumbering
{
    /// <summary>Short code of the document kind used in the number.</summary>
    public static string KindCode(PilotDocumentKind kind) => kind switch
    {
        PilotDocumentKind.Invoice => "СЧ",
        PilotDocumentKind.Act => "АКТ",
        PilotDocumentKind.Contract => "ДОГ",
        PilotDocumentKind.Nda => "НДА",
        _ => "ДОК",
    };

    /// <summary>Builds the number: <c>PREFIX-KIND-YYYY-NNNN</c>.</summary>
    public static string Format(string prefix, PilotDocumentKind kind, int year, int sequence)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new ArgumentException("Document number prefix cannot be empty.", nameof(prefix));
        }

        if (sequence <= 0)
        {
            throw new ArgumentException("Document sequence starts from one.", nameof(sequence));
        }

        return $"{prefix.Trim()}-{KindCode(kind)}-{year:D4}-{sequence:D4}";
    }
}
