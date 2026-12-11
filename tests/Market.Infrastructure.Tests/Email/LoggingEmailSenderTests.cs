using Market.Infrastructure.Email;

namespace Market.Infrastructure.Tests.Email;

public class LoggingEmailSenderTests
{
    [Fact]
    public async Task SendAsync_LogsRecipientAndSubject_NotBody()
    {
        var logger = new CapturingLogger<LoggingEmailSender>();
        var sender = new LoggingEmailSender(logger);

        var result = await sender.SendAsync(
            "seller@example.com", "Заявка одобрена", "<p>Секретная ссылка: /confirm/abc123</p>", CancellationToken.None);

        Assert.True(result);
        var message = Assert.Single(logger.Messages);
        Assert.Contains("seller@example.com", message);
        Assert.Contains("Заявка одобрена", message);
        Assert.DoesNotContain("Секретная ссылка", message);
        Assert.DoesNotContain("abc123", message);
    }
}
