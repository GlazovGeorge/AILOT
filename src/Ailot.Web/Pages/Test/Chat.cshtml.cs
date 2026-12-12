using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Built-in chat of the customer and the executor: the threads are attached to the deals and keep the full
/// history of the messages with the attachment names, so both sides see the same conversation.
/// </summary>
public sealed class ChatModel(AilotDbContext db) : PageModel
{
    /// <summary>Threads of the chat.</summary>
    public IReadOnlyList<ChatThread> Threads { get; private set; } = [];

    /// <summary>Opened thread.</summary>
    public ChatThread? Current { get; private set; }

    /// <summary>Messages of the opened thread.</summary>
    public IReadOnlyList<ChatMessage> Messages { get; private set; } = [];

    /// <summary>Author of the new message.</summary>
    [BindProperty]
    public string SendAuthor { get; set; } = string.Empty;

    /// <summary>Text of the new message.</summary>
    [BindProperty]
    public string SendText { get; set; } = string.Empty;

    /// <summary>Attachment name of the new message.</summary>
    [BindProperty]
    public string SendAttachment { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(Guid? threadId, CancellationToken cancellationToken)
    {
        await LoadAsync(threadId, cancellationToken);
    }

    /// <summary>Sends the message to the thread: both sides see it in the history.</summary>
    public async Task<IActionResult> OnPostSendAsync(Guid threadId, CancellationToken cancellationToken)
    {
        var thread = await db.ChatThreads.FirstOrDefaultAsync(item => item.Id == threadId, cancellationToken);
        if (thread is null)
        {
            await LoadAsync(null, cancellationToken);
            Error = "Чат не найден.";
            return Page();
        }

        try
        {
            db.ChatMessages.Add(new ChatMessage(thread.Id, SendAuthor, SendText, SendAttachment, DateTime.UtcNow));
            thread.Touch(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            Message = "Сообщение доставлено обеим сторонам (демо): уведомление о новом сообщении записано в чате.";
            SendText = string.Empty;
            SendAttachment = string.Empty;
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(thread.Id, cancellationToken);
        return Page();
    }

    private async Task LoadAsync(Guid? threadId, CancellationToken cancellationToken)
    {
        Threads = await db.ChatThreads
            .OrderByDescending(thread => thread.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
        Current = threadId is { } id
            ? Threads.FirstOrDefault(thread => thread.Id == id)
            : Threads.FirstOrDefault();
        if (Current is null)
        {
            Messages = [];
            return;
        }

        SendAuthor = string.IsNullOrWhiteSpace(SendAuthor) ? Current.CustomerName : SendAuthor;
        Messages = await db.ChatMessages
            .Where(message => message.ThreadId == Current.Id)
            .OrderBy(message => message.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
