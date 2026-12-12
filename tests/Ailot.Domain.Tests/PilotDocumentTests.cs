namespace Ailot.Domain.Tests;

public class PilotDocumentTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static PilotDocument Draft(PilotDocumentKind kind = PilotDocumentKind.Invoice) =>
        new(Guid.NewGuid(), kind, "AILOT-СЧ-2026-0001", 120_000_00, NowUtc);

    [Fact]
    public void Numbering_Format_KeepsKindYearAndSequence()
    {
        Assert.Equal("AILOT-СЧ-2026-0007", PilotDocumentNumbering.Format("AILOT", PilotDocumentKind.Invoice, 2026, 7));
        Assert.Equal("AILOT-АКТ-2026-0001", PilotDocumentNumbering.Format(" AILOT ", PilotDocumentKind.Act, 2026, 1));
        Assert.Equal("НДА", PilotDocumentNumbering.KindCode(PilotDocumentKind.Nda));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Numbering_EmptyPrefix_Throws(string prefix)
    {
        Assert.Throws<ArgumentException>(() => PilotDocumentNumbering.Format(prefix, PilotDocumentKind.Invoice, 2026, 1));
    }

    [Fact]
    public void Numbering_ZeroSequence_Throws()
    {
        Assert.Throws<ArgumentException>(() => PilotDocumentNumbering.Format("AILOT", PilotDocumentKind.Invoice, 2026, 0));
    }

    [Fact]
    public void Issue_Draft_BecomesIssued()
    {
        var document = Draft();

        document.Issue(NowUtc.AddHours(1));

        Assert.Equal(PilotDocumentStatus.Issued, document.Status);
        Assert.Equal(NowUtc.AddHours(1), document.IssuedAtUtc);
    }

    [Fact]
    public void Issue_Twice_Throws()
    {
        var document = Draft();
        document.Issue(NowUtc);

        Assert.Throws<InvalidOperationException>(() => document.Issue(NowUtc));
    }

    [Fact]
    public void Sign_Draft_Throws()
    {
        var document = Draft();

        Assert.Throws<InvalidOperationException>(() => document.SignByCustomer(NowUtc));
        Assert.Throws<InvalidOperationException>(() => document.SignByExecutor(NowUtc));
    }

    [Fact]
    public void Sign_BothSides_DocumentSigned()
    {
        var document = Draft();
        document.Issue(NowUtc);
        document.SignByCustomer(NowUtc.AddMinutes(5));

        Assert.Equal(PilotDocumentStatus.Issued, document.Status);

        document.SignByExecutor(NowUtc.AddMinutes(6));

        Assert.Equal(PilotDocumentStatus.Signed, document.Status);
        Assert.Equal(NowUtc.AddMinutes(5), document.SignedCustomerAtUtc);
        Assert.Equal(NowUtc.AddMinutes(6), document.SignedExecutorAtUtc);
    }

    [Fact]
    public void Sign_WithCertificates_CertificatesStored()
    {
        var document = Draft();
        document.Issue(NowUtc);

        document.SignByCustomer(NowUtc, "AILOT-CUST-1");
        document.SignByExecutor(NowUtc, "AILOT-EXEC-1");

        Assert.Equal("AILOT-CUST-1", document.CustomerSignatureCertificate);
        Assert.Equal("AILOT-EXEC-1", document.ExecutorSignatureCertificate);
        Assert.Equal(PilotDocumentStatus.Signed, document.Status);
    }

    [Fact]
    public void Sign_CertificateTooLong_Throws()
    {
        var document = Draft();
        document.Issue(NowUtc);

        Assert.Throws<ArgumentException>(() =>
            document.SignByCustomer(NowUtc, new string('x', PilotDocument.CertificateMaxLength + 1)));
    }

    [Fact]
    public void Edo_SendAndConfirm_Delivered()
    {
        var document = Draft();
        document.Issue(NowUtc);

        document.SendToEdo(NowUtc.AddMinutes(1));
        Assert.Equal(PilotDocumentEdoStatus.Sent, document.EdoStatus);

        document.ConfirmEdo(NowUtc.AddMinutes(2));
        Assert.Equal(PilotDocumentEdoStatus.Delivered, document.EdoStatus);
        Assert.Equal(NowUtc.AddMinutes(2), document.EdoDeliveredAtUtc);
    }

    [Fact]
    public void Edo_ConfirmWithoutSending_Throws()
    {
        var document = Draft();
        document.Issue(NowUtc);

        Assert.Throws<InvalidOperationException>(() => document.ConfirmEdo(NowUtc));
    }

    [Fact]
    public void Fill_Draft_KeepsContent()
    {
        var document = Draft(PilotDocumentKind.Contract);

        document.Fill("Этап 1: подготовка данных\nЭтап 2: демо", NowUtc);

        Assert.Equal("Этап 1: подготовка данных\nЭтап 2: демо", document.Content);
    }

    [Fact]
    public void Fill_Issued_Throws()
    {
        var document = Draft(PilotDocumentKind.Contract);
        document.Issue(NowUtc);

        Assert.Throws<InvalidOperationException>(() => document.Fill("условия", NowUtc));
    }

    [Fact]
    public void NewVersion_IncrementsVersionAndCopiesFields()
    {
        var document = Draft(PilotDocumentKind.Contract);
        document.Fill("условия", NowUtc);

        var next = document.NewVersion(NowUtc.AddHours(1));

        Assert.Equal(2, next.Version);
        Assert.Equal("условия", next.Content);
        Assert.Equal(document.PilotId, next.PilotId);
        Assert.Equal(document.Number, next.Number);
    }

    [Fact]
    public void NewVersion_Signed_Throws()
    {
        var document = Draft();
        document.Issue(NowUtc);
        document.SignByCustomer(NowUtc);
        document.SignByExecutor(NowUtc);

        Assert.Throws<InvalidOperationException>(() => document.NewVersion(NowUtc));
    }

    [Fact]
    public void Constructor_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PilotDocument(Guid.NewGuid(), PilotDocumentKind.Invoice, "AILOT-СЧ-2026-0001", -1, NowUtc));
    }
}
