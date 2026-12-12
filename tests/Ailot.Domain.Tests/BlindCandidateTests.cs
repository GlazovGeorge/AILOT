namespace Ailot.Domain.Tests;

public class BlindCandidateTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static BlindCandidate Create(int order = 1, string seller = "Glazov AI", int cases = 2) =>
        new(order, seller, "LLM, RAG, API", "Производство и логистика", cases, NowUtc);

    [Fact]
    public void Constructor_HiddenCandidate()
    {
        var candidate = Create();

        Assert.NotEqual(Guid.Empty, candidate.Id);
        Assert.False(candidate.IsRevealed);
        Assert.Equal("Исполнитель A", candidate.AnonymousLabel);
        Assert.Null(candidate.ShortlistedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptySeller_Throws(string seller)
    {
        Assert.Throws<ArgumentException>(() => Create(seller: seller));
    }

    [Fact]
    public void Constructor_ZeroOrder_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(order: 0));
    }

    [Fact]
    public void AnonymousLabel_MapsOrder()
    {
        Assert.Equal("Исполнитель A", Create(order: 1).AnonymousLabel);
        Assert.Equal("Исполнитель B", Create(order: 2).AnonymousLabel);
        Assert.Equal("Исполнитель C", Create(order: 3).AnonymousLabel);
        Assert.Equal("Исполнитель 5", Create(order: 5).AnonymousLabel);
    }

    [Fact]
    public void Shortlist_RevealsCandidate()
    {
        var candidate = Create();

        candidate.Shortlist(NowUtc.AddHours(1));

        Assert.True(candidate.IsRevealed);
        Assert.Equal(NowUtc.AddHours(1), candidate.ShortlistedAtUtc);
    }

    [Fact]
    public void Shortlist_Twice_Throws()
    {
        var candidate = Create();
        candidate.Shortlist(NowUtc);

        Assert.Throws<InvalidOperationException>(() => candidate.Shortlist(NowUtc));
    }

    [Fact]
    public void Reset_HidesCandidateAgain()
    {
        var candidate = Create();
        candidate.Shortlist(NowUtc);

        candidate.Reset();

        Assert.False(candidate.IsRevealed);
        Assert.Null(candidate.ShortlistedAtUtc);
    }
}
