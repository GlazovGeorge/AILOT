using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Rules and operations of the guarantee fund: the reserve that covers the refund of a failed pilot
/// when the escrow cannot return the money. The balance, the contribution and the payout limit come
/// from the platform settings.
/// </summary>
public static class GuaranteeFundService
{
    /// <summary>Initial balance of the reserve in kopecks, a platform setting.</summary>
    public static long InitialBalanceKopecks(IConfiguration configuration) =>
        configuration.GetValue("Platform:WarrantyFund:InitialBalanceKopecks", 30_000_000);

    /// <summary>Contribution from each paid pilot, percent, a platform setting.</summary>
    public static int ContributionPercent(IConfiguration configuration) =>
        configuration.GetValue("Platform:WarrantyFund:ContributionPercent", 2);

    /// <summary>Limit of one payout from the reserve in kopecks, a platform setting.</summary>
    public static long MaxPayoutKopecks(IConfiguration configuration) =>
        configuration.GetValue("Platform:WarrantyFund:MaxPayoutKopecks", 20_000_000);

    /// <summary>Loads the fund or creates it with the initial balance.</summary>
    public static async Task<GuaranteeFund> EnsureAsync(
        AilotDbContext db,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var fund = await db.GuaranteeFunds
            .Include(item => item.Operations)
            .OrderBy(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (fund is null)
        {
            fund = new GuaranteeFund(InitialBalanceKopecks(configuration), DateTime.UtcNow);
            db.GuaranteeFunds.Add(fund);
        }

        return fund;
    }

    /// <summary>Covers the refund of a failed pilot from the reserve when the rules allow it.</summary>
    public static async Task<GuaranteeFundOperation?> CoverFailureAsync(
        AilotDbContext db,
        IConfiguration configuration,
        Pilot pilot,
        long amountKopecks,
        CancellationToken cancellationToken = default)
    {
        if (amountKopecks <= 0)
        {
            return null;
        }

        var fund = await EnsureAsync(db, configuration, cancellationToken);
        var maxPayout = MaxPayoutKopecks(configuration);
        if (!fund.CanCover(amountKopecks, maxPayout))
        {
            return null;
        }

        var operation = fund.PayOut(
            amountKopecks,
            maxPayout,
            $"Возврат при провале пилота «{pilot.Title}»: эскроу деньги вернуть не может",
            pilot.Id,
            DateTime.UtcNow);
        db.GuaranteeFundOperations.Add(operation);
        return operation;
    }
}
