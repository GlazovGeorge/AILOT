using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Fraud scanner of the platform: checks the real demo data for review scoring, duplicate accounts and
/// payment anomalies and returns the signals that are not in the register yet. The scoring is a simple
/// heuristic of the platform, not an external anti-fraud service.
/// </summary>
public static class FraudScanner
{
    /// <summary>Finds the suspicious signals of the current data.</summary>
    public static async Task<IReadOnlyList<FraudSignal>> ScanAsync(
        AilotDbContext db,
        CancellationToken cancellationToken = default)
    {
        var signals = new List<FraudSignal>();
        var now = DateTime.UtcNow;

        var duplicateInn = await db.ExecutorVerifications
            .GroupBy(verification => verification.Inn)
            .Where(group => group.Count() > 1)
            .Select(group => new { Inn = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        foreach (var group in duplicateInn)
        {
            signals.Add(new FraudSignal(
                FraudSignalKind.AccountDuplicate,
                $"ИНН {group.Inn}",
                85,
                $"Одинаковый ИНН у {group.Count} аккаунтов исполнителей.",
                now));
        }

        var repeatedClients = await db.Escrows
            .GroupBy(escrow => escrow.ClientName)
            .Where(group => group.Count() > 1)
            .Select(group => new { Client = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        foreach (var group in repeatedClients)
        {
            signals.Add(new FraudSignal(
                FraudSignalKind.PaymentAnomaly,
                group.Client,
                70,
                $"Повторяющийся заказчик оплат: {group.Count} эскроу с одним названием — возможна схема возвратов.",
                now));
        }

        var suspiciousReviews = await db.Reviews.CountAsync(review => review.Text.Length < 10, cancellationToken);
        var duplicatedTexts = await db.Reviews
            .GroupBy(review => review.Text)
            .Where(group => group.Count() > 1)
            .CountAsync(cancellationToken);
        suspiciousReviews += duplicatedTexts;
        if (suspiciousReviews > 0)
        {
            signals.Add(new FraudSignal(
                FraudSignalKind.ReviewScoring,
                "Отзывы площадки",
                60,
                $"{suspiciousReviews} отзывов без содержательного текста или с повторяющимся текстом — возможна накрутка.",
                now));
        }

        return signals;
    }
}
