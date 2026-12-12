namespace Ailot.Domain.Tests;

public class ModerationItemTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static ModerationItem Create(
        ModerationItemKind kind = ModerationItemKind.Review,
        string title = "Отзыв",
        string content = "Всё понравилось") =>
        new(kind, title, content, NowUtc);

    [Fact]
    public void Constructor_PendingItem()
    {
        var item = Create();

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal(ModerationItemStatus.Pending, item.Status);
        Assert.Null(item.ModelHint);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => Create(title: title));
    }

    [Fact]
    public void Constructor_EmptyContent_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(content: " "));
    }

    [Fact]
    public void SetModelHint_Pending_SavesHint()
    {
        var item = Create();

        item.SetModelHint("Найдены маркеры", "проверить вручную", 30, NowUtc.AddMinutes(1));

        Assert.Equal("Найдены маркеры", item.ModelHint);
        Assert.Equal("проверить вручную", item.ProposedVerdict);
        Assert.Equal(30, item.CheckScore);
    }

    [Fact]
    public void SetModelHint_BadScore_Throws()
    {
        var item = Create();

        Assert.Throws<ArgumentOutOfRangeException>(() => item.SetModelHint("hint", "одобрить", 101, NowUtc));
    }

    [Fact]
    public void Approve_Pending_Closed()
    {
        var item = Create();

        item.Approve(NowUtc.AddHours(1));

        Assert.Equal(ModerationItemStatus.Approved, item.Status);
        Assert.Equal(NowUtc.AddHours(1), item.ReviewedAtUtc);
    }

    [Fact]
    public void Reject_Pending_Closed()
    {
        var item = Create();

        item.Reject(NowUtc);

        Assert.Equal(ModerationItemStatus.Rejected, item.Status);
    }

    [Fact]
    public void Close_Twice_Throws()
    {
        var item = Create();
        item.Approve(NowUtc);

        Assert.Throws<InvalidOperationException>(() => item.Reject(NowUtc));
    }

    [Fact]
    public void Labels_KindAndStatus()
    {
        Assert.Equal("карточка решения", ModerationItem.KindLabel(ModerationItemKind.ProductCard));
        Assert.Equal("ждёт решения", ModerationItem.StatusLabel(ModerationItemStatus.Pending));
    }
}
