namespace Ailot.Domain;

/// <summary>Kind of a document that belongs to a pilot deal.</summary>
public enum PilotDocumentKind
{
    /// <summary>Счёт: invoice for the pilot money.</summary>
    Invoice,

    /// <summary>Акт: acceptance act of the pilot result.</summary>
    Act,

    /// <summary>Договор пилота: pilot contract.</summary>
    Contract,

    /// <summary>Соглашение о конфиденциальности: NDA.</summary>
    Nda,
}

/// <summary>State of a pilot document.</summary>
public enum PilotDocumentStatus
{
    /// <summary>Собран, но ещё не выставлен стороне.</summary>
    Draft,

    /// <summary>Выставлен: документ виден стороне и скачивается.</summary>
    Issued,

    /// <summary>Подписан обеими сторонами.</summary>
    Signed,
}

/// <summary>State of the electronic document exchange (ЭДО) of a document.</summary>
public enum PilotDocumentEdoStatus
{
    /// <summary>Документ не уходил в ЭДО.</summary>
    None,

    /// <summary>Отправлен партнёру ЭДО, ждёт подписи второй стороны.</summary>
    Sent,

    /// <summary>Вернулся подписанным через ЭДО.</summary>
    Delivered,
}

/// <summary>
/// A document of a pilot deal: invoice, acceptance act, pilot contract or NDA. The document is
/// assembled from the deal data (pilot, escrow, parties) and is downloaded or printed; the platform
/// keeps the numbering and the signing history. The identifier is a random GUID.
/// </summary>
public sealed class PilotDocument
{
    /// <summary>Width of the <c>Number</c> column.</summary>
    public const int NumberMaxLength = 40;

    /// <summary>Width of the <c>Content</c> column: the filled contract fields, if any.</summary>
    public const int ContentMaxLength = 20_000;

    /// <summary>Width of a signature certificate identifier.</summary>
    public const int CertificateMaxLength = 60;

    private PilotDocument()
    {
    }

    /// <summary>Creates a draft document of the pilot deal.</summary>
    public PilotDocument(Guid pilotId, PilotDocumentKind kind, string number, long amountKopecks, DateTime createdAtUtc)
    {
        if (pilotId == Guid.Empty)
        {
            throw new ArgumentException("Document must belong to a pilot.", nameof(pilotId));
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            throw new ArgumentException("Document number cannot be empty.", nameof(number));
        }

        if (number.Length > NumberMaxLength)
        {
            throw new ArgumentException($"Document number cannot be longer than {NumberMaxLength} characters.", nameof(number));
        }

        if (amountKopecks < 0)
        {
            throw new ArgumentException("Document amount cannot be negative.", nameof(amountKopecks));
        }

        Id = Guid.NewGuid();
        PilotId = pilotId;
        Kind = kind;
        Number = number.Trim();
        AmountKopecks = amountKopecks;
        Status = PilotDocumentStatus.Draft;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Pilot the document belongs to.</summary>
    public Guid PilotId { get; private set; }

    /// <summary>Kind of the document.</summary>
    public PilotDocumentKind Kind { get; private set; }

    /// <summary>Number kept by the platform, unique per kind and year.</summary>
    public string Number { get; private set; } = string.Empty;

    /// <summary>Version of the document, from one; a new version replaces the previous one.</summary>
    public int Version { get; private set; } = 1;

    /// <summary>Amount of the deal in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Current state.</summary>
    public PilotDocumentStatus Status { get; private set; }

    /// <summary>Filled fields of the document (conditions, terms), if any.</summary>
    public string? Content { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Moment the document was issued, UTC.</summary>
    public DateTime? IssuedAtUtc { get; private set; }

    /// <summary>Moment the customer signed, UTC.</summary>
    public DateTime? SignedCustomerAtUtc { get; private set; }

    /// <summary>Moment the executor signed, UTC.</summary>
    public DateTime? SignedExecutorAtUtc { get; private set; }

    /// <summary>State of the electronic exchange of the document.</summary>
    public PilotDocumentEdoStatus EdoStatus { get; private set; }

    /// <summary>Moment the document was sent to the electronic exchange, UTC.</summary>
    public DateTime? EdoSentAtUtc { get; private set; }

    /// <summary>Moment the signed document came back through the electronic exchange, UTC.</summary>
    public DateTime? EdoDeliveredAtUtc { get; private set; }

    /// <summary>Certificate of the customer signature, if the customer signed.</summary>
    public string? CustomerSignatureCertificate { get; private set; }

    /// <summary>Certificate of the executor signature, if the executor signed.</summary>
    public string? ExecutorSignatureCertificate { get; private set; }

    /// <summary>Issues the draft: the document becomes visible and downloadable for both sides.</summary>
    public void Issue(DateTime updatedAtUtc)
    {
        if (Status != PilotDocumentStatus.Draft)
        {
            throw new InvalidOperationException($"Only a draft document can be issued; the document is {Status}.");
        }

        Status = PilotDocumentStatus.Issued;
        IssuedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Fills the document fields (conditions, terms) before issuing.</summary>
    public void Fill(string content, DateTime updatedAtUtc)
    {
        if (Status != PilotDocumentStatus.Draft)
        {
            throw new InvalidOperationException($"Only a draft document can be filled; the document is {Status}.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Document content cannot be empty.", nameof(content));
        }

        if (content.Length > ContentMaxLength)
        {
            throw new ArgumentException($"Document content cannot be longer than {ContentMaxLength} characters.", nameof(content));
        }

        Content = content.Trim();
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Creates a new version of the document that replaces the current one.</summary>
    public PilotDocument NewVersion(DateTime updatedAtUtc)
    {
        if (Status == PilotDocumentStatus.Signed)
        {
            throw new InvalidOperationException("A signed document cannot get a new version.");
        }

        var next = new PilotDocument(PilotId, Kind, Number, AmountKopecks, updatedAtUtc)
        {
            Version = Version + 1,
            Content = Content,
        };

        return next;
    }

    /// <summary>The customer signs the issued document; the certificate identifies the signature.</summary>
    public void SignByCustomer(DateTime updatedAtUtc, string? certificate = null)
    {
        if (Status == PilotDocumentStatus.Draft)
        {
            throw new InvalidOperationException("A draft document cannot be signed.");
        }

        SignedCustomerAtUtc = updatedAtUtc;
        CustomerSignatureCertificate = NormalizeCertificate(certificate, nameof(certificate));
        CompleteWhenBothSigned(updatedAtUtc);
    }

    /// <summary>The executor signs the issued document; the certificate identifies the signature.</summary>
    public void SignByExecutor(DateTime updatedAtUtc, string? certificate = null)
    {
        if (Status == PilotDocumentStatus.Draft)
        {
            throw new InvalidOperationException("A draft document cannot be signed.");
        }

        SignedExecutorAtUtc = updatedAtUtc;
        ExecutorSignatureCertificate = NormalizeCertificate(certificate, nameof(certificate));
        CompleteWhenBothSigned(updatedAtUtc);
    }

    /// <summary>Sends the issued document to the electronic exchange.</summary>
    public void SendToEdo(DateTime updatedAtUtc)
    {
        if (Status == PilotDocumentStatus.Draft)
        {
            throw new InvalidOperationException("A draft document cannot be sent to the electronic exchange.");
        }

        EdoStatus = PilotDocumentEdoStatus.Sent;
        EdoSentAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>The signed document came back through the electronic exchange.</summary>
    public void ConfirmEdo(DateTime updatedAtUtc)
    {
        if (EdoStatus != PilotDocumentEdoStatus.Sent)
        {
            throw new InvalidOperationException($"Only a sent document can come back from the exchange; the document is {EdoStatus}.");
        }

        EdoStatus = PilotDocumentEdoStatus.Delivered;
        EdoDeliveredAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    private void CompleteWhenBothSigned(DateTime updatedAtUtc)
    {
        if (SignedCustomerAtUtc is not null && SignedExecutorAtUtc is not null)
        {
            Status = PilotDocumentStatus.Signed;
        }

        UpdatedAtUtc = updatedAtUtc;
    }

    private static string? NormalizeCertificate(string? certificate, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(certificate))
        {
            return null;
        }

        var trimmed = certificate.Trim();
        if (trimmed.Length > CertificateMaxLength)
        {
            throw new ArgumentException($"Signature certificate cannot be longer than {CertificateMaxLength} characters.", parameterName);
        }

        return trimmed;
    }
}
