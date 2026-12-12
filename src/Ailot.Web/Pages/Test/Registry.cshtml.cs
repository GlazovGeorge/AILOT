using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Public registry of bad actors: who broke the rules, why and until when the record can be removed.
/// The subject always has the right of reply in the same record; the operator adds records and removes
/// them under the conditions of the registry.
/// </summary>
public sealed class RegistryModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Records of the registry: active first, then removed.</summary>
    public IReadOnlyList<RegistryRecord> Records { get; private set; } = [];

    /// <summary>Removal term in months, a platform setting.</summary>
    public int RemovalMonths { get; private set; } = 6;

    /// <summary>Kind of a new record.</summary>
    [BindProperty]
    public string NewSubjectKind { get; set; } = nameof(RegistrySubjectKind.Executor);

    /// <summary>Name of the subject of a new record.</summary>
    [BindProperty]
    public string NewSubjectName { get; set; } = string.Empty;

    /// <summary>Reason of a new record.</summary>
    [BindProperty]
    public string NewReason { get; set; } = string.Empty;

    /// <summary>Answer of the subject.</summary>
    [BindProperty]
    public string ResponseText { get; set; } = string.Empty;

    /// <summary>Reason of the removal.</summary>
    [BindProperty]
    public string RemovalReasonText { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Adds a record to the registry.</summary>
    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<RegistrySubjectKind>(NewSubjectKind, ignoreCase: true, out var kind))
        {
            kind = RegistrySubjectKind.Executor;
        }

        try
        {
            db.RegistryRecords.Add(new RegistryRecord(
                kind,
                NewSubjectName,
                NewReason,
                RemovalMonths,
                DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Registry");
    }

    /// <summary>The subject publishes its answer to the record.</summary>
    public async Task<IActionResult> OnPostRespondAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await db.RegistryRecords.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (record is not null)
        {
            try
            {
                record.Respond(ResponseText, DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (ArgumentException error)
            {
                Error = error.Message;
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
            }
        }

        if (Error is not null)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Registry");
    }

    /// <summary>Removes the record under the conditions of the registry.</summary>
    public async Task<IActionResult> OnPostRemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await db.RegistryRecords.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (record is not null)
        {
            try
            {
                if (!record.CanBeRemoved(DateTime.UtcNow))
                {
                    throw new InvalidOperationException("Срок записи ещё не истёк: снять можно после даты, указанной в карточке.");
                }

                record.Remove(
                    string.IsNullOrWhiteSpace(RemovalReasonText) ? "Запись снята по условиям реестра." : RemovalReasonText,
                    DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
            }
            catch (ArgumentException error)
            {
                Error = error.Message;
            }
        }

        if (Error is not null)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Registry");
    }

    /// <summary>Human label of a record state.</summary>
    public static string StatusLabel(RegistryRecordStatus status) => status == RegistryRecordStatus.Removed ? "снята" : "действует";

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        RemovalMonths = configuration.GetValue("Platform:RegistryRemovalMonths", 6);
        Records = await db.RegistryRecords
            .OrderBy(record => record.Status)
            .ThenByDescending(record => record.PublishedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
    }
}
