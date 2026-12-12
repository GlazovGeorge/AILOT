namespace Ailot.Domain;

/// <summary>State of a reverse auction of a task.</summary>
public enum AuctionStatus
{
    /// <summary>Задача опубликована, ставки принимаются.</summary>
    Open,

    /// <summary>Заказчик выбрал ставку.</summary>
    Closed,
}

/// <summary>
/// One bid of an executor in a reverse auction: the price, the term and the comment. The bid history is
/// public, the customer picks one bid and the auction closes.
/// </summary>
public sealed class AuctionBid
{
    /// <summary>Width of the <c>ExecutorName</c> column.</summary>
    public const int ExecutorNameMaxLength = 200;

    /// <summary>Width of the <c>Comment</c> column.</summary>
    public const int CommentMaxLength = 1000;

    private AuctionBid()
    {
    }

    internal AuctionBid(Guid auctionId, string executorName, long priceKopecks, int days, string comment, DateTime createdAtUtc)
    {
        if (auctionId == Guid.Empty)
        {
            throw new ArgumentException("Bid must belong to an auction.", nameof(auctionId));
        }

        if (string.IsNullOrWhiteSpace(executorName))
        {
            throw new ArgumentException("Executor name cannot be empty.", nameof(executorName));
        }

        if (executorName.Length > ExecutorNameMaxLength)
        {
            throw new ArgumentException($"Executor name cannot be longer than {ExecutorNameMaxLength} characters.", nameof(executorName));
        }

        if (priceKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceKopecks), "Bid price must be positive.");
        }

        if (days is < 1 or > 365)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Bid term must be between 1 and 365 days.");
        }

        if (comment.Length > CommentMaxLength)
        {
            throw new ArgumentException($"Bid comment cannot be longer than {CommentMaxLength} characters.", nameof(comment));
        }

        Id = Guid.NewGuid();
        AuctionId = auctionId;
        ExecutorName = executorName.Trim();
        PriceKopecks = priceKopecks;
        Days = days;
        Comment = comment.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Auction the bid belongs to.</summary>
    public Guid AuctionId { get; private set; }

    /// <summary>Name of the executor who made the bid.</summary>
    public string ExecutorName { get; private set; } = string.Empty;

    /// <summary>Offered price in kopecks.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Offered term in days.</summary>
    public int Days { get; private set; }

    /// <summary>Comment of the executor.</summary>
    public string Comment { get; private set; } = string.Empty;

    /// <summary>Moment of the bid, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>
/// Reverse auction of a task: the customer publishes the task, the executors offer the price and the
/// term, the customer picks one bid and the history stays public. The auction does not move money: the
/// deal starts after the pick with the usual pilot and escrow.
/// </summary>
public sealed class ReverseAuction
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Kpi</c> column.</summary>
    public const int KpiMaxLength = 300;

    /// <summary>Width of the <c>CustomerName</c> column.</summary>
    public const int CustomerNameMaxLength = 300;

    private readonly List<AuctionBid> _bids = [];

    private ReverseAuction()
    {
    }

    /// <summary>Publishes the task for the bids.</summary>
    public ReverseAuction(string title, string kpi, string customerName, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Auction title cannot be empty.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Auction title cannot be longer than {TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(kpi))
        {
            throw new ArgumentException("Auction KPI cannot be empty.", nameof(kpi));
        }

        if (kpi.Length > KpiMaxLength)
        {
            throw new ArgumentException($"Auction KPI cannot be longer than {KpiMaxLength} characters.", nameof(kpi));
        }

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("Auction customer cannot be empty.", nameof(customerName));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Kpi = kpi.Trim();
        CustomerName = customerName.Trim();
        Status = AuctionStatus.Open;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the task.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Agreed KPI of the task.</summary>
    public string Kpi { get; private set; } = string.Empty;

    /// <summary>Customer who published the task.</summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public AuctionStatus Status { get; private set; }

    /// <summary>Bids in the order they were made.</summary>
    public IReadOnlyList<AuctionBid> Bids => _bids.OrderBy(bid => bid.CreatedAtUtc).ToList();

    /// <summary>Winning bid, if the customer already picked one.</summary>
    public AuctionBid? WinningBid => SelectedBidId is null ? null : _bids.FirstOrDefault(bid => bid.Id == SelectedBidId);

    /// <summary>Identifier of the picked bid.</summary>
    public Guid? SelectedBidId { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Adds a bid of an executor to the open auction.</summary>
    public AuctionBid AddBid(string executorName, long priceKopecks, int days, string comment, DateTime createdAtUtc)
    {
        if (Status != AuctionStatus.Open)
        {
            throw new InvalidOperationException("The auction is closed for new bids.");
        }

        var bid = new AuctionBid(Id, executorName, priceKopecks, days, comment, createdAtUtc);
        _bids.Add(bid);
        UpdatedAtUtc = createdAtUtc;
        return bid;
    }

    /// <summary>The customer picks a bid: the auction closes and the history keeps every bid.</summary>
    public void Select(Guid bidId, DateTime updatedAtUtc)
    {
        if (Status == AuctionStatus.Closed)
        {
            throw new InvalidOperationException("The auction is already closed.");
        }

        var bid = _bids.FirstOrDefault(item => item.Id == bidId)
            ?? throw new InvalidOperationException("The bid does not belong to the auction.");
        SelectedBidId = bid.Id;
        Status = AuctionStatus.Closed;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of the auction state.</summary>
    public static string StatusLabel(AuctionStatus status) => status == AuctionStatus.Closed ? "ставка выбрана" : "ставки принимаются";
}
