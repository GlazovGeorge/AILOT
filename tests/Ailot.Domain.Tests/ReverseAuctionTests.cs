namespace Ailot.Domain.Tests;

public class ReverseAuctionTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static ReverseAuction Create(string title = "Задача", string kpi = "KPI", string customer = "ООО «Ромашка»") =>
        new(title, kpi, customer, NowUtc);

    [Fact]
    public void Constructor_OpenAuction()
    {
        var auction = Create();

        Assert.NotEqual(Guid.Empty, auction.Id);
        Assert.Equal(AuctionStatus.Open, auction.Status);
        Assert.Empty(auction.Bids);
        Assert.Null(auction.WinningBid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => Create(title: title));
    }

    [Fact]
    public void AddBid_Open_AddsBid()
    {
        var auction = Create();

        auction.AddBid("Glazov AI", 240_000_00, 21, "Готовы", NowUtc.AddHours(1));

        Assert.Single(auction.Bids);
        Assert.Equal("Glazov AI", auction.Bids[0].ExecutorName);
        Assert.Equal(240_000_00, auction.Bids[0].PriceKopecks);
    }

    [Fact]
    public void AddBid_BadPrice_Throws()
    {
        var auction = Create();

        Assert.Throws<ArgumentOutOfRangeException>(() => auction.AddBid("X", 0, 21, string.Empty, NowUtc));
    }

    [Fact]
    public void AddBid_BadTerm_Throws()
    {
        var auction = Create();

        Assert.Throws<ArgumentOutOfRangeException>(() => auction.AddBid("X", 100, 0, string.Empty, NowUtc));
    }

    [Fact]
    public void Select_ClosesWithWinner()
    {
        var auction = Create();
        var bid = auction.AddBid("Glazov AI", 100_000_00, 21, "ok", NowUtc);

        auction.Select(bid.Id, NowUtc.AddDays(1));

        Assert.Equal(AuctionStatus.Closed, auction.Status);
        Assert.Equal(bid.Id, auction.WinningBid?.Id);
    }

    [Fact]
    public void AddBid_ClosedAuction_Throws()
    {
        var auction = Create();
        var bid = auction.AddBid("Glazov AI", 100_000_00, 21, "ok", NowUtc);
        auction.Select(bid.Id, NowUtc);

        Assert.Throws<InvalidOperationException>(() => auction.AddBid("Другой", 90_000_00, 20, "no", NowUtc));
    }

    [Fact]
    public void Select_ForeignBid_Throws()
    {
        var auction = Create();
        auction.AddBid("Glazov AI", 100_000_00, 21, "ok", NowUtc);

        Assert.Throws<InvalidOperationException>(() => auction.Select(Guid.NewGuid(), NowUtc));
    }

    [Fact]
    public void StatusLabel_Labels()
    {
        Assert.Equal("ставки принимаются", ReverseAuction.StatusLabel(AuctionStatus.Open));
        Assert.Equal("ставка выбрана", ReverseAuction.StatusLabel(AuctionStatus.Closed));
    }
}
