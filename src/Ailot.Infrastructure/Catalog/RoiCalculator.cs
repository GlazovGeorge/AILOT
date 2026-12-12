namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// ROI of the customer cabinet: the expected effect of the paid pilots. The effect share is a platform
/// setting, so the number is an estimate of the cabinet, not bookkeeping; the page says so.
/// </summary>
public static class RoiCalculator
{
    /// <summary>Estimate of the cabinet.</summary>
    /// <param name="PaidKopecks">Amount already paid for the pilots, kopecks.</param>
    /// <param name="EffectPercent">Expected effect of the pilots, percent from the settings.</param>
    public sealed record Result(long PaidKopecks, int EffectPercent, long ExpectedEffectKopecks, long NetKopecks);

    /// <summary>Estimates the expected effect of the paid pilots.</summary>
    public static Result Estimate(long paidKopecks, int effectPercent)
    {
        if (paidKopecks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(paidKopecks), "Paid amount cannot be negative.");
        }

        if (effectPercent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(effectPercent), "Effect percent must be 0..100.");
        }

        var expected = paidKopecks * effectPercent / 100;
        return new Result(paidKopecks, effectPercent, expected, expected - paidKopecks);
    }

    /// <summary>Month key of the cohort table, e.g. «2026-12».</summary>
    public static string MonthKey(DateTime momentUtc) => momentUtc.ToString("yyyy-MM");

    /// <summary>Cohort conversion share in percent, 0 when the cohort is empty.</summary>
    public static int Share(int part, int total) => total <= 0 ? 0 : (int)Math.Round(part * 100.0 / total);
}
