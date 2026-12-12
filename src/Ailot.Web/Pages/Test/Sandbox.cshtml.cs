using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Sandbox trainer on the synthetic datasets: the learner answers a question about the demo data, the
/// answer is checked and the correct answer opens the next lesson of the course.
/// </summary>
public sealed class SandboxModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Demo learner of the platform, a platform setting.</summary>
    public string LearnerName { get; private set; } = "Иван Глазов";

    /// <summary>Trainer tasks with the dataset preview and the last attempt.</summary>
    public IReadOnlyList<TaskRow> Tasks { get; private set; } = [];

    /// <summary>Message of the last check.</summary>
    public string? Message { get; private set; }

    /// <summary>True when the last checked answer was correct.</summary>
    public bool? LastCorrect { get; private set; }

    /// <summary>Task of the trainer with the preview of its dataset.</summary>
    public sealed record TaskRow(
        SandboxTask Task,
        string DatasetTitle,
        IReadOnlyList<string> Columns,
        IReadOnlyList<string[]> Preview,
        SandboxAttempt? LastAttempt,
        bool Solved);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Checks the learner answer; the correct answer opens the next lesson of the course.</summary>
    public async Task<IActionResult> OnPostCheckAsync(Guid taskId, string answer, CancellationToken cancellationToken)
    {
        var learner = Learner();
        var task = await db.SandboxTasks.FirstOrDefaultAsync(item => item.Id == taskId, cancellationToken);
        if (task is null)
        {
            await LoadAsync(cancellationToken);
            Message = "Задание не найдено.";
            return Page();
        }

        var correct = SandboxGrader.IsCorrect(task.ExpectedAnswer, answer);
        db.SandboxAttempts.Add(new SandboxAttempt(task.Id, learner, answer ?? string.Empty, correct, DateTime.UtcNow));
        if (correct)
        {
            var course = await db.LearningCourses
                .FirstOrDefaultAsync(item => item.Code == task.CourseCode, cancellationToken);
            if (course is not null)
            {
                var enrollment = await db.CourseEnrollments.FirstOrDefaultAsync(
                    item => item.CourseId == course.Id && item.LearnerName == learner,
                    cancellationToken);
                if (enrollment is null)
                {
                    enrollment = new CourseEnrollment(course.Id, learner, DateTime.UtcNow);
                    db.CourseEnrollments.Add(enrollment);
                }

                while (enrollment.LessonsDone < Math.Min(task.LessonIndex, course.LessonsCount))
                {
                    enrollment.CompleteLesson(course.LessonsCount, DateTime.UtcNow);
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        LastCorrect = correct;
        Message = correct
            ? $"Верно: {task.ExpectedAnswer}. Урок {task.LessonIndex} засчитан, следующий урок открыт."
            : "Неверно. Скачайте выборку на экране синтетических данных и пересчитайте.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private string Learner() =>
        configuration.GetValue("Platform:Learning:LearnerName", "Иван Глазов") ?? "Иван Глазов";

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        LearnerName = Learner();
        var tasks = await db.SandboxTasks
            .OrderBy(task => task.CourseCode)
            .ThenBy(task => task.LessonIndex)
            .ToListAsync(cancellationToken);
        var attempts = await db.SandboxAttempts
            .Where(attempt => attempt.LearnerName == LearnerName)
            .OrderByDescending(attempt => attempt.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var previewRows = configuration.GetValue("Platform:SyntheticDatasetRows", 40);
        Tasks = tasks
            .Select(task =>
            {
                var dataset = SyntheticDatasets.Find(task.DatasetCode);
                var rows = dataset?.Generate(Math.Min(previewRows, 5)) ?? [];
                var lastAttempt = attempts.FirstOrDefault(attempt => attempt.TaskId == task.Id);
                return new TaskRow(
                    task,
                    dataset?.Title ?? task.DatasetCode,
                    dataset?.Columns ?? [],
                    rows,
                    lastAttempt,
                    attempts.Any(attempt => attempt.TaskId == task.Id && attempt.IsCorrect));
            })
            .ToList();
    }
}
