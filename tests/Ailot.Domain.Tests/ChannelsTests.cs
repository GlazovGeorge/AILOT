namespace Ailot.Domain.Tests;

public class ChannelsTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Meeting_Constructor_StoresRoom()
    {
        var meeting = new VideoMeeting("Демо", "Пилот", "Заказчик, исполнитель", NowUtc.AddDays(1), "https://meet/demo", NowUtc);

        Assert.NotEqual(Guid.Empty, meeting.Id);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Null(meeting.RecordingUrl);
    }

    [Fact]
    public void Meeting_EmptyUrl_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new VideoMeeting("Демо", "Пилот", "Участники", NowUtc, " ", NowUtc));
    }

    [Fact]
    public void Meeting_Complete_StoresRecording()
    {
        var meeting = new VideoMeeting("Демо", "Пилот", "Участники", NowUtc, "https://meet/demo", NowUtc);

        meeting.Complete("https://rec/demo", NowUtc.AddHours(1));

        Assert.Equal(MeetingStatus.Completed, meeting.Status);
        Assert.Equal("https://rec/demo", meeting.RecordingUrl);
    }

    [Fact]
    public void BotSubscriber_Constructor_StoresChatId()
    {
        var subscriber = new BotSubscriber("ООО «Ромашка»", "1001", NowUtc);

        Assert.Equal("1001", subscriber.ChatId);
    }

    [Fact]
    public void BotSubscriber_EmptyChatId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new BotSubscriber("Имя", " ", NowUtc));
    }

    [Fact]
    public void BotMessage_Constructor_StoresDirection()
    {
        var message = new BotMessage(Guid.NewGuid(), BotMessageDirection.Incoming, "статус", NowUtc);

        Assert.Equal(BotMessageDirection.Incoming, message.Direction);
        Assert.Equal("статус", message.Text);
    }

    [Fact]
    public void BotMessage_EmptyText_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new BotMessage(Guid.NewGuid(), BotMessageDirection.Outgoing, " ", NowUtc));
    }

    [Fact]
    public void TelegramBot_StatusCommand_AnswersWithStatus()
    {
        var context = new Ailot.Infrastructure.Catalog.TelegramBot.Context("Пилот", "идёт", "/Catalog", "/Test/Pilot");

        var reply = Ailot.Infrastructure.Catalog.TelegramBot.Reply("статус", context);

        Assert.Contains("идёт", reply);
        Assert.Contains("Пилот", reply);
    }

    [Fact]
    public void TelegramBot_PaymentCommand_AnswersWithLink()
    {
        var context = new Ailot.Infrastructure.Catalog.TelegramBot.Context("Пилот", "идёт", "/Catalog", "/Test/Pilot");

        var reply = Ailot.Infrastructure.Catalog.TelegramBot.Reply("оплата", context);

        Assert.Contains("/Test/Pilot", reply);
    }

    [Fact]
    public void TelegramBot_HelpCommand_ListCommands()
    {
        var context = new Ailot.Infrastructure.Catalog.TelegramBot.Context("Пилот", "идёт", "/Catalog", "/Test/Pilot");

        var reply = Ailot.Infrastructure.Catalog.TelegramBot.Reply("помощь", context);

        Assert.Contains("статус", reply);
        Assert.Contains("каталог", reply);
    }

    [Fact]
    public void TelegramBot_UnknownCommand_HelpHint()
    {
        var context = new Ailot.Infrastructure.Catalog.TelegramBot.Context("Пилот", "идёт", "/Catalog", "/Test/Pilot");

        var reply = Ailot.Infrastructure.Catalog.TelegramBot.Reply("привет", context);

        Assert.Contains("Не понял", reply);
    }
}
