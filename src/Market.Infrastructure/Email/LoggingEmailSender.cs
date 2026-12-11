using Market.Application;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Email;

/// <summary>
/// Заглушка по умолчанию — пишет адрес и тему в лог и сразу отвечает успехом. Действует, пока
/// в конфигурации не задан SMTP-сервер: разработка и приёмка идут без живой почты, ровно как
/// заглушка службы подбора при отсутствии её адреса.
/// </summary>
internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task<bool> SendAsync(string toAddress, string subject, string bodyHtml, CancellationToken cancellationToken)
    {
        logger.LogInformation("Письмо (SMTP не настроен): {ToAddress} — {Subject}", toAddress, subject);
        return Task.FromResult(true);
    }
}
