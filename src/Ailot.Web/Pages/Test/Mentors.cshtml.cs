using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Mentorship marketplace: the mentor cards with the hourly price, the consultation booking and the
/// simulated payment. The booking is visible to both sides.
/// </summary>
public sealed class MentorsModel(AilotDbContext db) : PageModel
{
    /// <summary>Mentor cards with the bookings.</summary>
    public IReadOnlyList<MentorRow> Mentors { get; private set; } = [];

    /// <summary>Name of the junior team.</summary>
    [BindProperty]
    public string JuniorName { get; set; } = string.Empty;

    /// <summary>Start of the consultation, as typed.</summary>
    [BindProperty]
    public string StartsAtInput { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Mentor with the bookings.</summary>
    public sealed record MentorRow(Mentor Mentor, IReadOnlyList<MentorBooking> Bookings);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Books the consultation of the mentor.</summary>
    public async Task<IActionResult> OnPostBookAsync(Guid mentorId, CancellationToken cancellationToken)
    {
        var mentor = await db.Mentors.FirstOrDefaultAsync(item => item.Id == mentorId, cancellationToken);
        if (mentor is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Наставник не найден.";
            return Page();
        }

        if (!DateTime.TryParse(StartsAtInput, out var startsAt))
        {
            await LoadAsync(cancellationToken);
            Error = "Укажите дату и время консультации.";
            return Page();
        }

        try
        {
            var booking = new MentorBooking(
                mentor.Id,
                JuniorName,
                DateTime.SpecifyKind(startsAt, DateTimeKind.Local).ToUniversalTime(),
                mentor.RatePerHourKopecks,
                DateTime.UtcNow);
            db.MentorBookings.Add(booking);
            await db.SaveChangesAsync(cancellationToken);
            Message = $"Консультация с {mentor.Name} забронирована: {booking.StartsAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}. Оплатите её в списке бронирований.";
        }
        catch (ArgumentException error)
        {
            await LoadAsync(cancellationToken);
            Error = error.Message;
            return Page();
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Pays the booked consultation, simulated by the platform.</summary>
    public async Task<IActionResult> OnPostPayAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var booking = await db.MentorBookings.FirstOrDefaultAsync(item => item.Id == bookingId, cancellationToken);
        if (booking is not null && booking.Status == MentorBookingStatus.Booked)
        {
            booking.Pay(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            Message = "Оплата прошла (демо): консультация оплачена и подтверждена наставнику.";
        }

        return RedirectToPage("/Test/Mentors");
    }

    /// <summary>Cancels the booked consultation.</summary>
    public async Task<IActionResult> OnPostCancelAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var booking = await db.MentorBookings.FirstOrDefaultAsync(item => item.Id == bookingId, cancellationToken);
        if (booking is not null && booking.Status != MentorBookingStatus.Cancelled)
        {
            booking.Cancel(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Mentors");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var mentors = await db.Mentors
            .OrderByDescending(mentor => mentor.Verified)
            .ThenBy(mentor => mentor.Name)
            .ToListAsync(cancellationToken);
        var bookings = await db.MentorBookings
            .OrderByDescending(booking => booking.StartsAtUtc)
            .ToListAsync(cancellationToken);
        Mentors = mentors
            .Select(mentor => new MentorRow(
                mentor,
                bookings.Where(booking => booking.MentorId == mentor.Id).ToList()))
            .ToList();
    }
}
