namespace Ailot.Domain.Tests;

public class MessagingTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ChatThread_Constructor_StoresParties()
    {
        var thread = new ChatThread("Пилот", "ООО «Ромашка»", "Glazov AI", null, NowUtc);

        Assert.NotEqual(Guid.Empty, thread.Id);
        Assert.Equal("ООО «Ромашка»", thread.CustomerName);
        Assert.Null(thread.PilotId);
    }

    [Fact]
    public void ChatThread_EmptyDeal_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ChatThread(" ", "Клиент", "Исполнитель", null, NowUtc));
    }

    [Fact]
    public void ChatMessage_WithAttachment_StoresName()
    {
        var message = new ChatMessage(Guid.NewGuid(), "ООО «Ромашка»", "Файл во вложении", "access.pdf", NowUtc);

        Assert.Equal("access.pdf", message.AttachmentName);
        Assert.Equal("Файл во вложении", message.Text);
    }

    [Fact]
    public void ChatMessage_EmptyText_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ChatMessage(Guid.NewGuid(), "Автор", " ", null, NowUtc));
    }

    [Fact]
    public void ChatMessage_EmptyAttachment_Null()
    {
        var message = new ChatMessage(Guid.NewGuid(), "Автор", "Текст", " ", NowUtc);

        Assert.Null(message.AttachmentName);
    }

    [Fact]
    public void InboxItem_Assign_SetsOperatorAndStatus()
    {
        var item = new InboxItem(InboxChannel.Email, "buyer@demo.ru", "Счёт", "Пришлите счёт", NowUtc);

        item.Assign("Оператор площадки", NowUtc.AddMinutes(1));

        Assert.Equal(InboxStatus.InProgress, item.Status);
        Assert.Equal("Оператор площадки", item.AssignedTo);
    }

    [Fact]
    public void InboxItem_Resolve_ChangesStatus()
    {
        var item = new InboxItem(InboxChannel.Telegram, "@partner", "Вопрос", "Текст", NowUtc);

        item.Resolve(NowUtc.AddMinutes(1));

        Assert.Equal(InboxStatus.Resolved, item.Status);
    }

    [Fact]
    public void InboxItem_EmptyContact_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new InboxItem(InboxChannel.Chat, " ", "Тема", "Текст", NowUtc));
    }

    [Fact]
    public void InboxReply_Constructor_StoresText()
    {
        var reply = new InboxReply(Guid.NewGuid(), "Оператор", "Ответ отправлен", NowUtc);

        Assert.Equal("Ответ отправлен", reply.Text);
    }

    [Fact]
    public void InboxReply_EmptyText_Throws()
    {
        Assert.Throws<ArgumentException>(() => new InboxReply(Guid.NewGuid(), "Оператор", " ", NowUtc));
    }

    [Fact]
    public void ChannelAndStatus_Labels()
    {
        Assert.Equal("почта", InboxItem.ChannelLabel(InboxChannel.Email));
        Assert.Equal("Telegram", InboxItem.ChannelLabel(InboxChannel.Telegram));
        Assert.Equal("чат", InboxItem.ChannelLabel(InboxChannel.Chat));
        Assert.Equal("новое", InboxItem.StatusLabel(InboxStatus.New));
        Assert.Equal("в работе", InboxItem.StatusLabel(InboxStatus.InProgress));
        Assert.Equal("решено", InboxItem.StatusLabel(InboxStatus.Resolved));
    }
}
