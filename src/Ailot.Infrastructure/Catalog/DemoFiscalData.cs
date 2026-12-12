using Ailot.Domain;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Demo fiscal data of a 54-ФЗ receipt. No fiscal registrar is connected in the prototype, so the
/// numbers are simulated; the interface and the receipt itself say so instead of pretending otherwise.
/// </summary>
public static class DemoFiscalData
{
    /// <summary>Fiscal data string for the given receipt sequence, stable for the same sequence.</summary>
    public static string For(int sequence) =>
        $"ФН 9999078900000000 · ФД {sequence:D5} · ФПД {1_000_000_000L + (sequence * 137L):D10}";
}
