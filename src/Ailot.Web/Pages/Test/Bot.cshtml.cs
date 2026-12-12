using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Demo Telegram bot of the platform: the subscriber list, the dialog history and the command handler that
/// answers with the pilot status, the catalog link, the payment link or the help. The bot is simulated on
/// the platform, the Telegram API is not connected.
/// </summary>
public sealed class BotModel(AilotDbContext db) : PageModel
{
    /// <summary>Subscribers of the bot.</summary>
    public IReadOnlyList<BotSubscriber> Subscribers { get; private set; } = [];

    /// <summary>Arbitrary chosen subscriber of the dialog.</summary>
    public BotSubscriber? Current { get; private set; }

    /// <summary>Messages of the dialog.</summary>
    public IReadOnlyList<BotMessage> Messages { get; private set; } = [];

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    [BindProperty]
    public string NewName { get; set; } = string.Empty;

    [BindProperty]
    public string NewChatId { get; set; } = string.Empty;

    [BindProperty]
    public string CommandText { get; set; } = string.Empty;

    public async Task OnGetAsync(Guid? subscriberId, CancellationToken cancellationToken)
    {
        await LoadAsync(subscriberId, cancellationToken);
    }

    /// <summary>Subscribes the user to the bot.</summary>
    public async Task<IActionResult> OnPostSubscribeAsync(CancellationToken cancellationToken)
    {
        try
        {
            db.BotSubscribers.Add(new BotSubscriber(NewName, NewChatId, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Подписчик добавлен: бот будет присылать статусы в этот чат (демо).";
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(null, cancellationToken);
        return Page();
    }

    /// <summary>Receives the command and sends the answer of the bot.</summary>
    public async Task<IActionResult> OnPostSendAsync(Guid subscriberId, CancellationToken cancellationToken)
    {
        var subscriber = await db.BotSubscribers.FirstOrDefaultAsync(item => item.Id == subscriberId, cancellationToken);
        if (subscriber is null)
        {
            await LoadAsync(null, cancellationToken);
            Error = "Подписчик не найден.";
            return Page();
        }

        var pilot = await db.Pilots
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var context = new TelegramBot.Context(
            pilot?.Title ?? "пилот пока не создан",
            pilot is null ? "нет" : TelegramBot.PilotStatusLabel(pilot.Status),
            "/Catalog",
            "/Test/Pilot");
        var reply = TelegramBot.Reply(CommandText, context);
        db.BotMessages.AddRange(
            new BotMessage(subscriber.Id, BotMessageDirection.Incoming, CommandText, DateTime.UtcNow),
            new BotMessage(subscriber.Id, BotMessageDirection.Outgoing, reply, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Message = "Бот ответил — ответ сохранён в истории диалога.";
        CommandText = string.Empty;
        await LoadAsync(subscriber.Id, cancellationToken);
        return Page();
    }

    private async Task LoadAsync(Guid? subscriberId, CancellationToken cancellationToken)
    {
        Subscribers = await db.BotSubscribers
            .OrderBy(subscriber => subscriber.Name)
            .ToListAsync(cancellationToken);
        Current = subscriberId is { } id
            ? Subscribers.FirstOrDefault(subscriber => subscriber.Id == id)
            : Subscribers.FirstOrDefault();
        if (Current is null)
        {
            Messages = [];
            return;
        }

        Messages = await db.BotMessages
            .Where(message => message.SubscriberId == Current.Id)
            .OrderBy(message => message.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
