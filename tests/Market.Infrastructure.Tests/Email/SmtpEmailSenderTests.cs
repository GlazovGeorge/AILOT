using Market.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Email;

public class SmtpEmailSenderTests
{
    [Fact]
    public async Task SendAsync_ServerRefusesConnection_ReturnsFalseWithoutThrowing()
    {
        var options = Options.Create(new EmailOptions
        {
            Host = "127.0.0.1",
            Port = 1,
            EnableSsl = false,
            FromAddress = "noreply@example.com",
            FromName = "Маркетплейс",
            TimeoutSeconds = 3,
        });
        var sender = new SmtpEmailSender(options, new CapturingLogger<SmtpEmailSender>());

        var result = await sender.SendAsync(
            "seller@example.com", "Тема", "<p>Тело</p>", CancellationToken.None);

        Assert.False(result);
    }
}
