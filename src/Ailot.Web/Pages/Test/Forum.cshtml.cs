using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Industry forum: questions with the moderation, the answers of the executors and the usefulness rating.
/// </summary>
public sealed class ForumModel(AilotDbContext db) : PageModel
{
    /// <summary>Active industry filter.</summary>
    public string? Industry { get; private set; }

    /// <summary>Industries of the approved questions.</summary>
    public IReadOnlyList<string> Industries { get; private set; } = [];

    /// <summary>Approved questions with the answers.</summary>
    public IReadOnlyList<QuestionRow> Approved { get; private set; } = [];

    /// <summary>Questions on moderation.</summary>
    public IReadOnlyList<QuestionRow> Pending { get; private set; } = [];

    /// <summary>Title of a new question.</summary>
    [BindProperty]
    public string AskTitle { get; set; } = string.Empty;

    /// <summary>Body of a new question.</summary>
    [BindProperty]
    public string AskBody { get; set; } = string.Empty;

    /// <summary>Industry of a new question.</summary>
    [BindProperty]
    public string AskIndustry { get; set; } = string.Empty;

    /// <summary>Author of a new question.</summary>
    [BindProperty]
    public string AskAuthor { get; set; } = string.Empty;

    /// <summary>Author of a new answer.</summary>
    [BindProperty]
    public string AnswerAuthor { get; set; } = string.Empty;

    /// <summary>Body of a new answer.</summary>
    [BindProperty]
    public string AnswerBody { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Question with the answers.</summary>
    public sealed record QuestionRow(ForumQuestion Question, IReadOnlyList<ForumAnswer> Answers);

    public async Task OnGetAsync(string? industry, CancellationToken cancellationToken)
    {
        Industry = string.IsNullOrWhiteSpace(industry) ? null : industry.Trim();
        await LoadAsync(cancellationToken);
    }

    /// <summary>Asks the question: it waits for the moderation.</summary>
    public async Task<IActionResult> OnPostAskAsync(CancellationToken cancellationToken)
    {
        try
        {
            db.ForumQuestions.Add(new ForumQuestion(AskTitle, AskBody, AskIndustry, AskAuthor, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Вопрос отправлен на модерацию: после одобрения он появится в ленте.";
            AskTitle = string.Empty;
            AskBody = string.Empty;
            AskAuthor = string.Empty;
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Approves the question: it becomes visible on the forum.</summary>
    public async Task<IActionResult> OnPostApproveAsync(Guid questionId, CancellationToken cancellationToken)
    {
        var question = await db.ForumQuestions.FirstOrDefaultAsync(item => item.Id == questionId, cancellationToken);
        if (question is not null && question.Status == ForumQuestionStatus.Pending)
        {
            question.Approve(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            Message = "Вопрос одобрен и опубликован в ленте.";
        }

        return RedirectToPage("/Test/Forum");
    }

    /// <summary>Rejects the question.</summary>
    public async Task<IActionResult> OnPostRejectAsync(Guid questionId, CancellationToken cancellationToken)
    {
        var question = await db.ForumQuestions.FirstOrDefaultAsync(item => item.Id == questionId, cancellationToken);
        if (question is not null && question.Status == ForumQuestionStatus.Pending)
        {
            question.Reject(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Forum");
    }

    /// <summary>Answers the approved question.</summary>
    public async Task<IActionResult> OnPostAnswerAsync(Guid questionId, CancellationToken cancellationToken)
    {
        var question = await db.ForumQuestions.FirstOrDefaultAsync(item => item.Id == questionId, cancellationToken);
        if (question is null || question.Status != ForumQuestionStatus.Approved)
        {
            await LoadAsync(cancellationToken);
            Error = "Ответить можно только на одобренный вопрос.";
            return Page();
        }

        try
        {
            db.ForumAnswers.Add(new ForumAnswer(question.Id, AnswerAuthor, AnswerBody, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Ответ опубликован.";
            AnswerBody = string.Empty;
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Marks the answer useful.</summary>
    public async Task<IActionResult> OnPostUsefulAsync(Guid answerId, CancellationToken cancellationToken)
    {
        var answer = await db.ForumAnswers.FirstOrDefaultAsync(item => item.Id == answerId, cancellationToken);
        if (answer is not null)
        {
            answer.MarkUseful();
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Forum");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var questions = await db.ForumQuestions
            .OrderByDescending(question => question.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var answers = await db.ForumAnswers
            .OrderByDescending(answer => answer.UsefulVotes)
            .ThenBy(answer => answer.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        Industries = questions
            .Where(question => question.Status == ForumQuestionStatus.Approved)
            .Select(question => question.Industry)
            .Distinct()
            .OrderBy(value => value)
            .ToList();

        var approved = questions.Where(question => question.Status == ForumQuestionStatus.Approved).ToList();
        if (Industry is not null)
        {
            approved = approved.Where(question => question.Industry == Industry).ToList();
        }

        Approved = approved
            .Select(question => new QuestionRow(
                question,
                answers.Where(answer => answer.QuestionId == question.Id).ToList()))
            .ToList();
        Pending = questions
            .Where(question => question.Status == ForumQuestionStatus.Pending)
            .Select(question => new QuestionRow(
                question,
                answers.Where(answer => answer.QuestionId == question.Id).ToList()))
            .ToList();
    }
}
