using System.Text.Json;

namespace Ailot.Infrastructure.Analysis;

/// <summary>JSON helpers of the analysis module: one serializer configuration for stored documents.</summary>
internal static class AnalysisJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serializes a document for a JSON column.</summary>
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>Deserializes a document from a JSON column; a broken document is a defect, not an empty value.</summary>
    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options)
        ?? throw new InvalidOperationException("Документ анализа повреждён и не читается.");
}
