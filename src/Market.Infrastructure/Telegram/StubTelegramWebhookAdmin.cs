using Market.Application;

namespace Market.Infrastructure.Telegram;

/// <summary>Без токена бота — управлять вебхуком нечем. Тот же приём, что и у отправки сообщений.</summary>
internal sealed class StubTelegramWebhookAdmin : ITelegramWebhookAdmin
{
    private const string NotConfigured = "Токен бота не настроен — действие недоступно.";

    public Task<TelegramWebhookAdminResult> SetWebhookAsync(string webhookUrl, CancellationToken cancellationToken) =>
        Task.FromResult(new TelegramWebhookAdminResult(false, NotConfigured));

    public Task<TelegramWebhookAdminResult> GetWebhookInfoAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new TelegramWebhookAdminResult(false, NotConfigured));
}
