namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Demo Telegram bot of the platform: recognises the commands and answers with the status, the catalog
/// link, the payment link or the help. The Telegram API is not connected in the prototype.
/// </summary>
public static class TelegramBot
{
    /// <summary>Context the bot answers from.</summary>
    /// <param name="PilotTitle">Title of the latest pilot.</param>
    /// <param name="PilotStatus">Status of the latest pilot.</param>
    /// <param name="CatalogPath">Path of the catalog.</param>
    /// <param name="PaymentPath">Path of the payment screen.</param>
    public sealed record Context(string PilotTitle, string PilotStatus, string CatalogPath, string PaymentPath);

    /// <summary>Builds the answer of the bot to the command.</summary>
    public static string Reply(string command, Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var text = (command ?? string.Empty).Trim().ToLowerInvariant();
        if (text.Length == 0)
        {
            return "Напишите команду: «статус», «каталог», «оплата» или «помощь».";
        }

        if (text.Contains("статус", StringComparison.Ordinal))
        {
            return $"Пилот «{context.PilotTitle}»: {context.PilotStatus}. Обновления приходят в этот чат.";
        }

        if (text.Contains("оплат", StringComparison.Ordinal) || text.Contains("pay", StringComparison.Ordinal))
        {
            return $"Оплата пилота: {context.PaymentPath} (демо). После оплаты пришлём чек и статус.";
        }

        if (text.Contains("каталог", StringComparison.Ordinal) || text.Contains("решен", StringComparison.Ordinal))
        {
            return $"Каталог решений с подтверждёнными кейсами: {context.CatalogPath}.";
        }

        if (text.Contains("помощ", StringComparison.Ordinal) || text.Contains("help", StringComparison.Ordinal))
        {
            return "Команды бота: «статус» — статус пилота, «каталог» — каталог решений, «оплата» — ссылка на оплату, «помощь» — эта подсказка.";
        }

        return "Не понял команду. Напишите «помощь», чтобы увидеть список команд.";
    }

    /// <summary>Human label of the pilot status for the bot.</summary>
    public static string PilotStatusLabel(Ailot.Domain.PilotStatus status) => status switch
    {
        Ailot.Domain.PilotStatus.Running => "идёт",
        Ailot.Domain.PilotStatus.Confirmed => "подтверждён",
        Ailot.Domain.PilotStatus.Failed => "провален",
        _ => "черновик",
    };
}
