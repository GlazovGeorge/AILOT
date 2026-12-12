namespace Ailot.Domain.Tests;

public class ExecutorVerificationTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static ExecutorVerification Create(
        ExecutorLegalForm form = ExecutorLegalForm.Company,
        string inn = "7701234567",
        string ogrn = "1027700132195",
        string owner = "Георгий Глазов",
        int sellerId = 19) =>
        new(sellerId, form, inn, ogrn, owner, NowUtc);

    [Fact]
    public void Constructor_PendingRequest()
    {
        var verification = Create();

        Assert.NotEqual(Guid.Empty, verification.Id);
        Assert.Equal(19, verification.SellerId);
        Assert.Equal(ExecutorLegalForm.Company, verification.LegalForm);
        Assert.Equal(ExecutorVerificationStatus.Pending, verification.Status);
        Assert.Equal(NowUtc, verification.SubmittedAtUtc);
        Assert.Null(verification.OwnerIdentityConfirmedAtUtc);
    }

    [Fact]
    public void Constructor_EmptySeller_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(sellerId: 0));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345678901")]
    [InlineData("1234567890123456")]
    [InlineData("77O1234567")]
    public void Constructor_BadInn_Throws(string inn)
    {
        Assert.Throws<ArgumentException>(() => Create(inn: inn));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("10277001321")]
    [InlineData("3045001160001577")]
    public void Constructor_BadOgrn_Throws(string ogrn)
    {
        Assert.Throws<ArgumentException>(() => Create(ogrn: ogrn));
    }

    [Fact]
    public void Constructor_EmptyOwner_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(owner: "  "));
    }

    [Fact]
    public void Approve_Pending_Verified()
    {
        var verification = Create();

        verification.Approve(NowUtc.AddHours(2));

        Assert.Equal(ExecutorVerificationStatus.Verified, verification.Status);
        Assert.Equal(NowUtc.AddHours(2), verification.ReviewedAtUtc);
        Assert.Equal(NowUtc.AddHours(2), verification.OwnerIdentityConfirmedAtUtc);
        Assert.Null(verification.RejectReason);
    }

    [Fact]
    public void Approve_Twice_Throws()
    {
        var verification = Create();
        verification.Approve(NowUtc);

        Assert.Throws<InvalidOperationException>(() => verification.Approve(NowUtc));
    }

    [Fact]
    public void Reject_WritesReason()
    {
        var verification = Create();

        verification.Reject("ИНН не совпадает с реестром", NowUtc.AddHours(1));

        Assert.Equal(ExecutorVerificationStatus.Rejected, verification.Status);
        Assert.Equal("ИНН не совпадает с реестром", verification.RejectReason);
    }

    [Fact]
    public void Reject_EmptyReason_Throws()
    {
        var verification = Create();

        Assert.Throws<ArgumentException>(() => verification.Reject(" ", NowUtc));
    }

    [Fact]
    public void Resubmit_AfterRejection_SetsPending()
    {
        var verification = Create();
        verification.Reject("данные не подтверждены", NowUtc);

        verification.Resubmit(ExecutorLegalForm.SelfEmployed, "770123456700", "304500116000151", "Мария Ковалёва", NowUtc.AddDays(1));

        Assert.Equal(ExecutorVerificationStatus.Pending, verification.Status);
        Assert.Equal(ExecutorLegalForm.SelfEmployed, verification.LegalForm);
        Assert.Equal("770123456700", verification.Inn);
        Assert.Null(verification.RejectReason);
        Assert.Equal(NowUtc.AddDays(1), verification.SubmittedAtUtc);
    }

    [Fact]
    public void Resubmit_OnPending_Throws()
    {
        var verification = Create();

        Assert.Throws<InvalidOperationException>(() =>
            verification.Resubmit(ExecutorLegalForm.Company, "7701234567", "1027700132195", "Имя", NowUtc));
    }
}
