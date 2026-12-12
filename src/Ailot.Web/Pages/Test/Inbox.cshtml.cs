using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Unified inbox of the operator: the requests from the chat, the mail, the Telegram and the partner
/// channels in one list with the assignment to the operator, the reply templates and the replies.
/// </summary>
public sealed class InboxModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Active channel filter.</summary>
    public string? Channel { get; private set; }

    /// <summary>Active status filter.</summary>
    public string? StatusFilter { get; private set; }

    /// <summary>Inbox items with the replies.</summary>
    public IReadOnlyList<ItemRow> Items { get; private set; } = [];

    /// <summary>Reply templates from the settings.</summary>
    public IReadOnlyList<(string Code, string Text)> Templates { get; private set; } = [];

    /// <summary>Operators available for the assignment.</summary>
    public IReadOnlyList<string> Operators { get; private set; } = [];

    /// <summary>Number of the new items.</summary>
    public int NewCount { get; private set; }

    /// <summary>Number of the items in progress.</summary>
    public int InProgressCount { get; private set; }

    /// <summary>Number of the resolved items.</summary>
    public int ResolvedCount { get; private set; }

    /// <summary>Chosen reply template.</summary>
    [BindProperty]
    public string ReplyTemplate { get; set; } = string.Empty;

    /// <summary>Comment of the reply.</summary>
    [BindProperty]
    public string ReplyComment { get; set; } = string.Empty;

    /// <summary>Operator of the assignment.</summary>
    [BindProperty]
    public string OperatorName { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Inbox item with the replies.</summary>
    public sealed record ItemRow(InboxItem Item, IReadOnlyList<InboxReply> Replies);

    public async Task OnGetAsync(string? channel, string? status, CancellationToken cancellationToken)
    {
        Channel = string.IsNullOrWhiteSpace(channel) ? null : channel.Trim();
        StatusFilter = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        await LoadAsync(cancellationToken);
    }

    /// <summary>Assigns the item to the operator.</summary>
    public async Task<IActionResult> OnPostAssignAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var item = await db.InboxItems.FirstOrDefaultAsync(entry => entry.Id == itemId, cancellationToken);
        if (item is not null && !string.IsNullOrWhiteSpace(OperatorName))
        {
            item.Assign(OperatorName, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            Message = $"Обращение назначено на {OperatorName}.";
        }

        return RedirectToPage("/Test/Inbox");
    }

    /// <summary>Replies to the item with the template and the comment.</summary>
    public async Task<IActionResult> OnPostReplyAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var item = await db.InboxItems.FirstOrDefaultAsync(entry => entry.Id == itemId, cancellationToken);
        if (item is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Обращение не найдено.";
            return Page();
        }

        var template = Templates.FirstOrDefault(entry => entry.Code == ReplyTemplate);
        var text = string.Join(" ", new[] { template.Text, ReplyComment }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        if (string.IsNullOrWhiteSpace(text))
        {
            await LoadAsync(cancellationToken);
            Error = "Выберите шаблон или напишите текст ответа.";
            return Page();
        }

        var author = string.IsNullOrWhiteSpace(item.AssignedTo) ? "Оператор площадки" : item.AssignedTo!;
        if (item.Status == InboxStatus.New)
        {
            item.Assign(author, DateTime.UtcNow);
        }

        db.InboxReplies.Add(new InboxReply(item.Id, author, text, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Message = "Ответ сохранён: обращение получило ответ, статус — в работе.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Marks the item resolved.</summary>
    public async Task<IActionResult> OnPostResolveAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var item = await db.InboxItems.FirstOrDefaultAsync(entry => entry.Id == itemId, cancellationToken);
        if (item is not null && item.Status != InboxStatus.Resolved)
        {
            item.Resolve(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Inbox");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Templates = configuration.GetSection("Platform:Inbox:Templates").GetChildren()
            .Select(section => (Code: section["Code"] ?? string.Empty, Text: section["Text"] ?? string.Empty))
            .Where(entry => entry.Code.Length > 0 && entry.Text.Length > 0)
            .ToList();
        Operators = configuration.GetSection("Platform:Inbox:Operators").Get<string[]>()
            ?? ["Оператор площадки"];

        var items = await db.InboxItems
            .OrderBy(item => item.Status)
            .ThenByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var replies = await db.InboxReplies.ToListAsync(cancellationToken);
        NewCount = items.Count(item => item.Status == InboxStatus.New);
        InProgressCount = items.Count(item => item.Status == InboxStatus.InProgress);
        ResolvedCount = items.Count(item => item.Status == InboxStatus.Resolved);

        if (Channel is not null && Enum.TryParse<InboxChannel>(Channel, ignoreCase: true, out var parsedChannel))
        {
            items = items.Where(item => item.Channel == parsedChannel).ToList();
        }

        if (StatusFilter is not null && Enum.TryParse<InboxStatus>(StatusFilter, ignoreCase: true, out var parsedStatus))
        {
            items = items.Where(item => item.Status == parsedStatus).ToList();
        }

        Items = items
            .Select(item => new ItemRow(
                item,
                replies.Where(reply => reply.ItemId == item.Id).OrderBy(reply => reply.CreatedAtUtc).ToList()))
            .ToList();
    }
}
