namespace Ailot.Domain.Tests;

public class DemoSlotTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static DemoSlot Create(
        DemoSlotKind kind = DemoSlotKind.Demo,
        int duration = 45,
        string executor = "Glazov AI") =>
        new(executor, kind, NowUtc.AddDays(1), duration);

    [Fact]
    public void Constructor_FreeSlot()
    {
        var slot = Create();

        Assert.NotEqual(Guid.Empty, slot.Id);
        Assert.Equal(DemoSlotStatus.Free, slot.Status);
        Assert.Null(slot.CustomerName);
        Assert.Equal(NowUtc.AddDays(1).AddMinutes(45), slot.EndsAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(481)]
    public void Constructor_BadDuration_Throws(int duration)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(duration: duration));
    }

    [Fact]
    public void Constructor_EmptyExecutor_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(executor: " "));
    }

    [Fact]
    public void Book_FreeSlot_Books()
    {
        var slot = Create();

        slot.Book("ООО «Ромашка»", NowUtc);

        Assert.Equal(DemoSlotStatus.Booked, slot.Status);
        Assert.Equal("ООО «Ромашка»", slot.CustomerName);
        Assert.Equal(NowUtc, slot.BookedAtUtc);
    }

    [Fact]
    public void Book_EmptyCustomer_Throws()
    {
        var slot = Create();

        Assert.Throws<ArgumentException>(() => slot.Book(" ", NowUtc));
    }

    [Fact]
    public void Book_Twice_Throws()
    {
        var slot = Create();
        slot.Book("ООО «Ромашка»", NowUtc);

        Assert.Throws<InvalidOperationException>(() => slot.Book("ООО «Другой»", NowUtc));
    }

    [Fact]
    public void Cancel_Booked_FreesSlot()
    {
        var slot = Create();
        slot.Book("ООО «Ромашка»", NowUtc);

        slot.Cancel();

        Assert.Equal(DemoSlotStatus.Free, slot.Status);
        Assert.Null(slot.CustomerName);
    }

    [Fact]
    public void Cancel_FreeSlot_Throws()
    {
        var slot = Create();

        Assert.Throws<InvalidOperationException>(() => slot.Cancel());
    }

    [Fact]
    public void Labels_KindAndStatus()
    {
        Assert.Equal("демо", DemoSlot.KindLabel(DemoSlotKind.Demo));
        Assert.Equal("интервью", DemoSlot.KindLabel(DemoSlotKind.Interview));
        Assert.Equal("свободен", DemoSlot.StatusLabel(DemoSlotStatus.Free));
        Assert.Equal("забронирован", DemoSlot.StatusLabel(DemoSlotStatus.Booked));
    }
}
