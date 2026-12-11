using Market.Application;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Telegram;

/// <summary>
/// Заглушка по умолчанию — пишет в лог и отвечает успехом, пока не настроен токен бота. Тот же
/// приём, что <c>LoggingEmailSender</c>.
/// </summary>
internal sealed class LoggingTelegramNotifier(ILogger<LoggingTelegramNotifier> logger) : ITelegramNotifier
{
    public Task<bool> SendAsync(long chatId, string text, CancellationToken cancellationToken)
    {
        logger.LogInformation("Telegram (токен не настроен): чат {ChatId}", chatId);
        return Task.FromResult(true);
    }
}
