namespace Ailot.Domain.Tests;

public class SolutionAuditTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static SolutionAudit Create(long price = 1_500_000, int productId = 128) =>
        new(productId, 22, price, NowUtc);

    [Fact]
    public void Constructor_RequestedAudit()
    {
        var audit = Create();

        Assert.NotEqual(Guid.Empty, audit.Id);
        Assert.Equal(128, audit.ProductId);
        Assert.Equal(22, audit.SellerId);
        Assert.Equal(1_500_000, audit.PriceKopecks);
        Assert.Equal(SolutionAuditStatus.Requested, audit.Status);
        Assert.Null(audit.ScorePercent);
    }

    [Fact]
    public void Constructor_EmptyProduct_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(productId: 0));
    }

    [Fact]
    public void Constructor_NegativePrice_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(price: -1));
    }

    [Fact]
    public void Start_Requested_InProgress()
    {
        var audit = Create();

        audit.Start(NowUtc.AddHours(1));

        Assert.Equal(SolutionAuditStatus.InProgress, audit.Status);
        Assert.Equal(NowUtc.AddHours(1), audit.StartedAtUtc);
    }

    [Fact]
    public void Start_Twice_Throws()
    {
        var audit = Create();
        audit.Start(NowUtc);

        Assert.Throws<InvalidOperationException>(() => audit.Start(NowUtc));
    }

    [Fact]
    public void Complete_InProgress_Completed()
    {
        var audit = Create();
        audit.Start(NowUtc);

        audit.Complete(83, "✓ пункт 1 — пройдено", "Результат: допустимо", NowUtc.AddHours(2));

        Assert.Equal(SolutionAuditStatus.Completed, audit.Status);
        Assert.Equal(83, audit.ScorePercent);
        Assert.Equal("✓ пункт 1 — пройдено", audit.Findings);
        Assert.Equal("Результат: допустимо", audit.Report);
        Assert.Equal(NowUtc.AddHours(2), audit.CompletedAtUtc);
    }

    [Fact]
    public void Complete_WithoutStart_Throws()
    {
        var audit = Create();

        Assert.Throws<InvalidOperationException>(() => audit.Complete(80, "findings", "report", NowUtc));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Complete_ScoreOutOfRange_Throws(int score)
    {
        var audit = Create();
        audit.Start(NowUtc);

        Assert.Throws<ArgumentOutOfRangeException>(() => audit.Complete(score, "findings", "report", NowUtc));
    }

    [Fact]
    public void Complete_EmptyFindings_Throws()
    {
        var audit = Create();
        audit.Start(NowUtc);

        Assert.Throws<ArgumentException>(() => audit.Complete(80, " ", "report", NowUtc));
    }
}
