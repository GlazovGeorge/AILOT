namespace Ailot.Domain.Tests;

public class FraudSignalTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static FraudSignal Create(
        FraudSignalKind kind = FraudSignalKind.PaymentAnomaly,
        string subject = "ООО «Балтлес»",
        int risk = 70,
        string details = "Повторяющийся заказчик оплат") =>
        new(kind, subject, risk, details, NowUtc);

    [Fact]
    public void Constructor_NewSignal()
    {
        var signal = Create();

        Assert.NotEqual(Guid.Empty, signal.Id);
        Assert.Equal(FraudSignalStatus.New, signal.Status);
        Assert.Equal(70, signal.RiskScore);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_BadRisk_Throws(int risk)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(risk: risk));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptySubject_Throws(string subject)
    {
        Assert.Throws<ArgumentException>(() => Create(subject: subject));
    }

    [Fact]
    public void Confirm_NewSignal_Confirmed()
    {
        var signal = Create();

        signal.Confirm(NowUtc.AddHours(1));

        Assert.Equal(FraudSignalStatus.Confirmed, signal.Status);
        Assert.Equal(NowUtc.AddHours(1), signal.ReviewedAtUtc);
    }

    [Fact]
    public void Dismiss_NewSignal_Dismissed()
    {
        var signal = Create();

        signal.Dismiss(NowUtc);

        Assert.Equal(FraudSignalStatus.Dismissed, signal.Status);
    }

    [Fact]
    public void Block_NewSignal_Blocked()
    {
        var signal = Create();

        signal.Block(NowUtc);

        Assert.Equal(FraudSignalStatus.Blocked, signal.Status);
    }

    [Fact]
    public void Review_Twice_Throws()
    {
        var signal = Create();
        signal.Confirm(NowUtc);

        Assert.Throws<InvalidOperationException>(() => signal.Dismiss(NowUtc));
        Assert.Throws<InvalidOperationException>(() => signal.Block(NowUtc));
    }

    [Fact]
    public void Labels_KindAndStatus()
    {
        Assert.Equal("накрутка отзывов", FraudSignal.KindLabel(FraudSignalKind.ReviewScoring));
        Assert.Equal("дубли аккаунтов", FraudSignal.KindLabel(FraudSignalKind.AccountDuplicate));
        Assert.Equal("аномалия оплат", FraudSignal.KindLabel(FraudSignalKind.PaymentAnomaly));
        Assert.Equal("новый", FraudSignal.StatusLabel(FraudSignalStatus.New));
    }
}
