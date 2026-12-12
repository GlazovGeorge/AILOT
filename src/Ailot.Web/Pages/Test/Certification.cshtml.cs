using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Certification of the young specialists by the micro-courses: the learner enrolls in a course, completes
/// the lessons and gets the badge. The badges are shown in the learner profile on the same screen.
/// </summary>
public sealed class CertificationModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Demo learner of the platform, a platform setting.</summary>
    public string LearnerName { get; private set; } = "Иван Глазов";

    /// <summary>Courses with the enrollment of the learner, when enrolled.</summary>
    public IReadOnlyList<CourseRow> Courses { get; private set; } = [];

    /// <summary>Courses the learner completed with the badge.</summary>
    public IReadOnlyList<CourseRow> Badges { get; private set; } = [];

    /// <summary>Row of the course list with the enrollment.</summary>
    public sealed record CourseRow(LearningCourse Course, CourseEnrollment? Enrollment);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    /// <summary>Enrolls the learner in the course.</summary>
    public async Task<IActionResult> OnPostEnrollAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var learner = Learner();
        var course = await db.LearningCourses.FirstOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is not null)
        {
            var exists = await db.CourseEnrollments.AnyAsync(
                enrollment => enrollment.CourseId == courseId && enrollment.LearnerName == learner,
                cancellationToken);
            if (!exists)
            {
                db.CourseEnrollments.Add(new CourseEnrollment(course.Id, learner, DateTime.UtcNow));
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return RedirectToPage("/Test/Certification");
    }

    /// <summary>Completes the next lesson of the course; the last lesson issues the badge.</summary>
    public async Task<IActionResult> OnPostCompleteAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var learner = Learner();
        var course = await db.LearningCourses.FirstOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null)
        {
            return RedirectToPage("/Test/Certification");
        }

        var enrollment = await db.CourseEnrollments.FirstOrDefaultAsync(
            item => item.CourseId == courseId && item.LearnerName == learner,
            cancellationToken);
        if (enrollment is null)
        {
            enrollment = new CourseEnrollment(course.Id, learner, DateTime.UtcNow);
            db.CourseEnrollments.Add(enrollment);
        }

        enrollment.CompleteLesson(course.LessonsCount, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Certification");
    }

    /// <summary>Clears the progress of the course for a new demonstration round.</summary>
    public async Task<IActionResult> OnPostResetAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var learner = Learner();
        var enrollment = await db.CourseEnrollments.FirstOrDefaultAsync(
            item => item.CourseId == courseId && item.LearnerName == learner,
            cancellationToken);
        if (enrollment is not null)
        {
            enrollment.Reset(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Certification");
    }

    private string Learner() =>
        configuration.GetValue("Platform:Learning:LearnerName", "Иван Глазов") ?? "Иван Глазов";

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        LearnerName = Learner();
        var courses = await db.LearningCourses
            .OrderBy(course => course.Title)
            .ToListAsync(cancellationToken);
        var enrollments = await db.CourseEnrollments
            .Where(enrollment => enrollment.LearnerName == LearnerName)
            .ToListAsync(cancellationToken);
        Courses = courses
            .Select(course => new CourseRow(course, enrollments.FirstOrDefault(enrollment => enrollment.CourseId == course.Id)))
            .ToList();
        Badges = Courses
            .Where(row => row.Enrollment?.HasBadge == true)
            .ToList();
    }
}
