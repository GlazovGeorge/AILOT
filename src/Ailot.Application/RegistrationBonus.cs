namespace Ailot.Application;

/// <summary>Registration offer through 14 December 2026 inclusive, Moscow time.</summary>
public static class RegistrationBonus
{
    public const string ClaimType = "ailot:department-report-assistant-bonus";
    public static readonly DateTimeOffset EndsAtUtc = new(2026, 12, 14, 21, 0, 0, TimeSpan.Zero);
    public static bool IsAvailableAt(DateTimeOffset now) => now < EndsAtUtc;
}
