using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Webinars and demo days of the platform: the schedule, the registration and the questions to the
/// speakers. The questions of the participants are visible to the organizer on the same screen.
/// </summary>
public sealed class WebinarsModel(AilotDbContext db) : PageModel
{
    /// <summary>Upcoming webinars.</summary>
    public IReadOnlyList<WebinarRow> Upcoming { get; private set; } = [];

    /// <summary>Past webinars.</summary>
    public IReadOnlyList<WebinarRow> Past { get; private set; } = [];

    /// <summary>Name of the participant.</summary>
    [BindProperty]
    public string ParticipantName { get; set; } = string.Empty;

    /// <summary>Email of the participant.</summary>
    [BindProperty]
    public string ParticipantEmail { get; set; } = string.Empty;

    /// <summary>Question to the speaker.</summary>
    [BindProperty]
    public string Question { get; set; } = string.Empty;

    /// <summary>Message after the registration.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Webinar with the registrations.</summary>
    public sealed record WebinarRow(Webinar Webinar, IReadOnlyList<WebinarRegistration> Registrations);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Registers the participant for the webinar with the question to the speaker.</summary>
    public async Task<IActionResult> OnPostRegisterAsync(Guid webinarId, CancellationToken cancellationToken)
    {
        var webinar = await db.Webinars.FirstOrDefaultAsync(item => item.Id == webinarId, cancellationToken);
        if (webinar is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Вебинар не найден.";
            return Page();
        }

        var registrations = await db.WebinarRegistrations
            .Where(registration => registration.WebinarId == webinarId)
            .ToListAsync(cancellationToken);
        if (registrations.Any(registration => string.Equals(registration.Email, ParticipantEmail.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            await LoadAsync(cancellationToken);
            Error = "Этот адрес уже записан на вебинар.";
            return Page();
        }

        if (registrations.Count >= webinar.Capacity)
        {
            await LoadAsync(cancellationToken);
            Error = "Мест на вебинаре не осталось.";
            return Page();
        }

        try
        {
            db.WebinarRegistrations.Add(new WebinarRegistration(
                webinar.Id,
                ParticipantName,
                ParticipantEmail,
                Question ?? string.Empty,
                DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ArgumentException error)
        {
            await LoadAsync(cancellationToken);
            Error = error.Message;
            return Page();
        }

        Message = $"Вы записаны на «{webinar.Title}». Ссылка на комнату: {webinar.JoinUrl} (демо). Вопрос передан спикеру.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var webinars = await db.Webinars
            .OrderBy(webinar => webinar.StartsAtUtc)
            .ToListAsync(cancellationToken);
        var registrations = await db.WebinarRegistrations
            .OrderByDescending(registration => registration.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var rows = webinars
            .Select(webinar => new WebinarRow(
                webinar,
                registrations.Where(registration => registration.WebinarId == webinar.Id).ToList()))
            .ToList();
        var now = DateTime.UtcNow;
        Upcoming = rows.Where(row => row.Webinar.StartsAtUtc >= now).ToList();
        Past = rows.Where(row => row.Webinar.StartsAtUtc < now).ToList();
    }
}
