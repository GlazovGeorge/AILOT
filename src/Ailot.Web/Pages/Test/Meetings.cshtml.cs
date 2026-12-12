using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Video meetings of the deals: the room link, the meeting in the task and the recording link after the
/// meeting. The VKS provider is not connected: the links are demo stubs.
/// </summary>
public sealed class MeetingsModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Scheduled meetings.</summary>
    public IReadOnlyList<VideoMeeting> Upcoming { get; private set; } = [];

    /// <summary>Completed meetings with the recording.</summary>
    public IReadOnlyList<VideoMeeting> Past { get; private set; } = [];

    /// <summary>Base url of the demo room, a platform setting.</summary>
    public string JoinBaseUrl { get; private set; } = "https://meet.ailot.demo/";

    /// <summary>Base url of the demo recording, a platform setting.</summary>
    public string RecordingBaseUrl { get; private set; } = "https://rec.ailot.demo/";

    /// <summary>Title of a new meeting.</summary>
    [BindProperty]
    public string NewTitle { get; set; } = string.Empty;

    /// <summary>Deal of a new meeting.</summary>
    [BindProperty]
    public string NewDeal { get; set; } = string.Empty;

    /// <summary>Participants of a new meeting.</summary>
    [BindProperty]
    public string NewParticipants { get; set; } = string.Empty;

    /// <summary>Start of a new meeting, as typed.</summary>
    [BindProperty]
    public string NewStartsAt { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Schedules the video meeting with the room link.</summary>
    public async Task<IActionResult> OnPostScheduleAsync(CancellationToken cancellationToken)
    {
        if (!DateTime.TryParse(NewStartsAt, out var startsAt))
        {
            await LoadAsync(cancellationToken);
            Error = "Укажите дату и время встречи.";
            return Page();
        }

        try
        {
            var id = Guid.NewGuid().ToString("N")[..8];
            db.VideoMeetings.Add(new VideoMeeting(
                NewTitle,
                NewDeal,
                NewParticipants,
                DateTime.SpecifyKind(startsAt, DateTimeKind.Local).ToUniversalTime(),
                $"{JoinBaseUrl}{id}",
                DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Встреча создана: ссылка на комнату приложена к сделке.";
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Completes the meeting and stores the recording link.</summary>
    public async Task<IActionResult> OnPostCompleteAsync(Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await db.VideoMeetings.FirstOrDefaultAsync(item => item.Id == meetingId, cancellationToken);
        if (meeting is not null && meeting.Status == MeetingStatus.Scheduled)
        {
            meeting.Complete($"{RecordingBaseUrl}{meeting.Id:N}", DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Meetings");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        JoinBaseUrl = configuration.GetValue("Platform:Meetings:JoinBaseUrl", "https://meet.ailot.demo/")!;
        RecordingBaseUrl = configuration.GetValue("Platform:Meetings:RecordingBaseUrl", "https://rec.ailot.demo/")!;
        var meetings = await db.VideoMeetings
            .OrderBy(meeting => meeting.StartsAtUtc)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        Upcoming = meetings.Where(meeting => meeting.Status == MeetingStatus.Scheduled && meeting.StartsAtUtc >= now).ToList();
        Past = meetings.Where(meeting => meeting.Status == MeetingStatus.Completed || meeting.StartsAtUtc < now).ToList();
    }
}
