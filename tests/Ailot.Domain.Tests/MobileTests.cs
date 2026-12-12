namespace Ailot.Domain.Tests;

public class MobileTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PushSubscription_Constructor_Active()
    {
        var subscription = new PwaPushSubscription("/pwa/push/1", "pilot-status", NowUtc);

        Assert.True(subscription.IsActive);
        Assert.NotEqual(Guid.Empty, subscription.Id);
    }

    [Fact]
    public void PushSubscription_EmptyEndpoint_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PwaPushSubscription(" ", "topics", NowUtc));
    }

    [Fact]
    public void PushSubscription_CancelAndRestore()
    {
        var subscription = new PwaPushSubscription("/pwa/push/1", "topics", NowUtc);

        subscription.Cancel();
        Assert.False(subscription.IsActive);

        subscription.Restore();
        Assert.True(subscription.IsActive);
    }

    [Fact]
    public void PushMessage_Constructor_StoresTitle()
    {
        var message = new PwaPushMessage(Guid.NewGuid(), "Статус пилота", "Пилот идёт", NowUtc);

        Assert.Equal("Статус пилота", message.Title);
        Assert.Equal("Пилот идёт", message.Body);
    }

    [Fact]
    public void PushMessage_EmptyTitle_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PwaPushMessage(Guid.NewGuid(), " ", "Текст", NowUtc));
    }
}
