using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Verification of executors: the legal form, the INN/OGRN requisites and the owner of the account are
/// submitted once, the operator confirms them and the executor profile gets the verified badge.
/// </summary>
public sealed class VerificationModel(AilotDbContext db, IOutputCacheStore cacheStore) : PageModel
{
    /// <summary>Executor with its verification record, if submitted.</summary>
    public sealed record Row(Seller Seller, ExecutorVerification? Verification);

    /// <summary>Executors and their verification state.</summary>
    public IReadOnlyList<Row> Rows { get; private set; } = [];

    /// <summary>Seller chosen in the submission form.</summary>
    [BindProperty]
    public string SelectedSellerId { get; set; } = string.Empty;

    /// <summary>Legal form chosen in the submission form.</summary>
    [BindProperty]
    public string LegalForm { get; set; } = nameof(ExecutorLegalForm.Company);

    /// <summary>INN typed in the submission form.</summary>
    [BindProperty]
    public string Inn { get; set; } = string.Empty;

    /// <summary>OGRN typed in the submission form.</summary>
    [BindProperty]
    public string Ogrn { get; set; } = string.Empty;

    /// <summary>Owner name typed in the submission form.</summary>
    [BindProperty]
    public string OwnerName { get; set; } = string.Empty;

    /// <summary>Reason of a rejection.</summary>
    [BindProperty]
    public string RejectReason { get; set; } = string.Empty;

    /// <summary>Last validation error of the submission form.</summary>
    public string? FormError { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    /// <summary>Submits or resends the requisites of the executor.</summary>
    public async Task<IActionResult> OnPostSubmitAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(SelectedSellerId, out var sellerId)
            || !await db.Sellers.AnyAsync(seller => seller.Id == sellerId, cancellationToken))
        {
            FormError = "Выберите исполнителя.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (!Enum.TryParse<ExecutorLegalForm>(LegalForm, ignoreCase: true, out var legalForm))
        {
            legalForm = ExecutorLegalForm.Company;
        }

        var now = DateTime.UtcNow;
        var existing = await db.ExecutorVerifications
            .FirstOrDefaultAsync(verification => verification.SellerId == sellerId, cancellationToken);
        try
        {
            if (existing is null)
            {
                db.ExecutorVerifications.Add(new ExecutorVerification(sellerId, legalForm, Inn, Ogrn, OwnerName, now));
            }
            else if (existing.Status == ExecutorVerificationStatus.Rejected)
            {
                existing.Resubmit(legalForm, Inn, Ogrn, OwnerName, now);
            }
            else
            {
                await LoadAsync(cancellationToken);
                return Page();
            }

            await db.SaveChangesAsync(cancellationToken);
            await EvictSellerCacheAsync(sellerId, cancellationToken);
        }
        catch (ArgumentException error)
        {
            FormError = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Verification");
    }

    /// <summary>The operator confirms the requisites and the identity of the account owner.</summary>
    public async Task<IActionResult> OnPostApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var verification = await db.ExecutorVerifications.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (verification is not null && verification.Status == ExecutorVerificationStatus.Pending)
        {
            verification.Approve(DateTime.UtcNow);
            var seller = await db.Sellers.FirstOrDefaultAsync(item => item.Id == verification.SellerId, cancellationToken);
            if (seller is not null && seller.VerifiedAtUtc is null)
            {
                seller.Verify(DateTime.UtcNow);
            }

            await db.SaveChangesAsync(cancellationToken);
            await EvictSellerCacheAsync(verification.SellerId, cancellationToken);
        }

        return RedirectToPage("/Test/Verification");
    }

    /// <summary>The operator rejects the requisites: the executor has to send them again.</summary>
    public async Task<IActionResult> OnPostRejectAsync(Guid id, CancellationToken cancellationToken)
    {
        var verification = await db.ExecutorVerifications.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (verification is not null && verification.Status == ExecutorVerificationStatus.Pending)
        {
            var reason = string.IsNullOrWhiteSpace(RejectReason) ? "Данные не подтверждены оператором." : RejectReason;
            verification.Reject(reason, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            await EvictSellerCacheAsync(verification.SellerId, cancellationToken);
        }

        return RedirectToPage("/Test/Verification");
    }

    private async Task EvictSellerCacheAsync(int sellerId, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(item => item.Id == sellerId, cancellationToken);
        if (seller is not null)
        {
            await cacheStore.EvictByTagAsync($"seller:{seller.Slug.Value}", cancellationToken);
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var sellers = await db.Sellers.OrderBy(seller => seller.Name).ToListAsync(cancellationToken);
        var verifications = await db.ExecutorVerifications.ToListAsync(cancellationToken);
        var bySeller = verifications.ToDictionary(verification => verification.SellerId);
        Rows = sellers
            .Select(seller => new Row(seller, bySeller.GetValueOrDefault(seller.Id)))
            .ToList();
    }

    /// <summary>Human label of a legal form.</summary>
    public static string LegalFormLabel(ExecutorLegalForm form) => form switch
    {
        ExecutorLegalForm.Company => "юридическое лицо",
        ExecutorLegalForm.IndividualEntrepreneur => "ИП",
        ExecutorLegalForm.SelfEmployed => "самозанятый",
        _ => "физическое лицо",
    };

    /// <summary>Human label of a verification status.</summary>
    public static string StatusLabel(ExecutorVerificationStatus status) => status switch
    {
        ExecutorVerificationStatus.Verified => "подтверждён",
        ExecutorVerificationStatus.Rejected => "отклонён",
        _ => "на проверке",
    };
}
