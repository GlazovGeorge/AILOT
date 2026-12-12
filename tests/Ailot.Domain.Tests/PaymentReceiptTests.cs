namespace Ailot.Domain.Tests;

public class PaymentReceiptTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    private static PaymentReceipt Create(
        Guid? escrowId = null,
        long amount = 120_000_00,
        PaymentMethod method = PaymentMethod.Sbp,
        string number = "AILOT-ЧЕК-2026-0001",
        string fiscal = "ФН 9999078900000000 · ФД 00001 · ФПД 1000000137") =>
        new(escrowId ?? Guid.NewGuid(), Guid.NewGuid(), amount, method, number, fiscal, NowUtc);

    [Fact]
    public void Numbering_Format_KeepsYearAndSequence()
    {
        Assert.Equal("AILOT-ЧЕК-2026-0003", PaymentReceiptNumbering.Format("AILOT", 2026, 3));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Numbering_EmptyPrefix_Throws(string prefix)
    {
        Assert.Throws<ArgumentException>(() => PaymentReceiptNumbering.Format(prefix, 2026, 1));
    }

    [Fact]
    public void Constructor_RegistersReceipt()
    {
        var receipt = Create(method: PaymentMethod.Card);

        Assert.NotEqual(Guid.Empty, receipt.Id);
        Assert.Equal(120_000_00, receipt.AmountKopecks);
        Assert.Equal(PaymentMethod.Card, receipt.Method);
        Assert.Equal("AILOT-ЧЕК-2026-0001", receipt.Number);
        Assert.Equal(NowUtc, receipt.RegisteredAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_NonPositiveAmount_Throws(long amount)
    {
        Assert.Throws<ArgumentException>(() => Create(amount: amount));
    }

    [Fact]
    public void Constructor_EmptyEscrow_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PaymentReceipt(
            Guid.Empty, null, 100, PaymentMethod.Sbp, "AILOT-ЧЕК-2026-0001", "ФН 1", NowUtc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyNumber_Throws(string number)
    {
        Assert.Throws<ArgumentException>(() => Create(number: number));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyFiscalData_Throws(string fiscal)
    {
        Assert.Throws<ArgumentException>(() => Create(fiscal: fiscal));
    }

    [Fact]
    public void EscrowHold_StoresPaymentMethod()
    {
        var escrow = new Escrow(Guid.NewGuid(), "ООО «Ромашка»", 120_000_00, NowUtc);

        escrow.Hold(NowUtc, PaymentMethod.Card);

        Assert.Equal(EscrowStatus.Held, escrow.Status);
        Assert.Equal(PaymentMethod.Card, escrow.PaymentMethod);
    }
}
