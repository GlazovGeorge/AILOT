namespace Ailot.Domain;

/// <summary>Legal form of an executor.</summary>
public enum ExecutorLegalForm
{
    /// <summary>Юридическое лицо (ООО, АО).</summary>
    Company,

    /// <summary>Индивидуальный предприниматель.</summary>
    IndividualEntrepreneur,

    /// <summary>Самозанятый.</summary>
    SelfEmployed,

    /// <summary>Физическое лицо.</summary>
    Individual,
}

/// <summary>State of the executor verification.</summary>
public enum ExecutorVerificationStatus
{
    /// <summary>Реквизиты отправлены и ждут проверки оператором.</summary>
    Pending,

    /// <summary>Реквизиты и личность владельца подтверждены.</summary>
    Verified,

    /// <summary>Проверка отклонена: данные не подтверждены.</summary>
    Rejected,
}

/// <summary>
/// Verification of an executor: legal form, INN and OGRN requisites and the owner of the account.
/// Once the operator confirms the requisites and the identity of the owner, the executor profile gets
/// the verified badge. One verification record per seller.
/// </summary>
public sealed class ExecutorVerification
{
    /// <summary>Width of the <c>Inn</c> column.</summary>
    public const int InnMaxLength = 12;

    /// <summary>Width of the <c>Ogrn</c> column.</summary>
    public const int OgrnMaxLength = 15;

    /// <summary>Width of the <c>OwnerName</c> column.</summary>
    public const int OwnerNameMaxLength = 200;

    /// <summary>Width of the <c>RejectReason</c> column.</summary>
    public const int RejectReasonMaxLength = 300;

    private ExecutorVerification()
    {
    }

    /// <summary>Creates the verification request in the pending state.</summary>
    public ExecutorVerification(
        int sellerId,
        ExecutorLegalForm legalForm,
        string inn,
        string ogrn,
        string ownerName,
        DateTime submittedAtUtc)
    {
        if (sellerId <= 0)
        {
            throw new ArgumentException("Verification must belong to a seller.", nameof(sellerId));
        }

        if (!IsDigits(inn, 10, 12))
        {
            throw new ArgumentException("INN must contain 10 or 12 digits.", nameof(inn));
        }

        if (!IsDigits(ogrn, 13, 15))
        {
            throw new ArgumentException("OGRN must contain 13 or 15 digits.", nameof(ogrn));
        }

        if (string.IsNullOrWhiteSpace(ownerName))
        {
            throw new ArgumentException("Owner name cannot be empty.", nameof(ownerName));
        }

        if (ownerName.Length > OwnerNameMaxLength)
        {
            throw new ArgumentException($"Owner name cannot be longer than {OwnerNameMaxLength} characters.", nameof(ownerName));
        }

        Id = Guid.NewGuid();
        SellerId = sellerId;
        LegalForm = legalForm;
        Inn = inn.Trim();
        Ogrn = ogrn.Trim();
        OwnerName = ownerName.Trim();
        Status = ExecutorVerificationStatus.Pending;
        SubmittedAtUtc = submittedAtUtc;
        UpdatedAtUtc = submittedAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Seller the verification belongs to.</summary>
    public int SellerId { get; private set; }

    /// <summary>Legal form of the executor.</summary>
    public ExecutorLegalForm LegalForm { get; private set; }

    /// <summary>INN of the executor.</summary>
    public string Inn { get; private set; } = string.Empty;

    /// <summary>OGRN or OGRNIP of the executor.</summary>
    public string Ogrn { get; private set; } = string.Empty;

    /// <summary>Full name of the owner of the account.</summary>
    public string OwnerName { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public ExecutorVerificationStatus Status { get; private set; }

    /// <summary>Moment the request was submitted, UTC.</summary>
    public DateTime SubmittedAtUtc { get; private set; }

    /// <summary>Moment the request was reviewed, UTC.</summary>
    public DateTime? ReviewedAtUtc { get; private set; }

    /// <summary>Reason of the rejection, if rejected.</summary>
    public string? RejectReason { get; private set; }

    /// <summary>Moment the identity of the owner was confirmed, UTC.</summary>
    public DateTime? OwnerIdentityConfirmedAtUtc { get; private set; }

    /// <summary>The operator confirms the requisites and the identity of the account owner.</summary>
    public void Approve(DateTime reviewedAtUtc)
    {
        if (Status != ExecutorVerificationStatus.Pending)
        {
            throw new InvalidOperationException($"Only a pending verification can be approved; the verification is {Status}.");
        }

        Status = ExecutorVerificationStatus.Verified;
        OwnerIdentityConfirmedAtUtc = reviewedAtUtc;
        ReviewedAtUtc = reviewedAtUtc;
        RejectReason = null;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>The operator rejects the requisites: the executor has to send them again.</summary>
    public void Reject(string reason, DateTime reviewedAtUtc)
    {
        if (Status != ExecutorVerificationStatus.Pending)
        {
            throw new InvalidOperationException($"Only a pending verification can be rejected; the verification is {Status}.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Rejection reason cannot be empty.", nameof(reason));
        }

        if (reason.Length > RejectReasonMaxLength)
        {
            throw new ArgumentException($"Rejection reason cannot be longer than {RejectReasonMaxLength} characters.", nameof(reason));
        }

        Status = ExecutorVerificationStatus.Rejected;
        RejectReason = reason.Trim();
        OwnerIdentityConfirmedAtUtc = null;
        ReviewedAtUtc = reviewedAtUtc;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>The executor sends the corrected requisites after a rejection.</summary>
    public void Resubmit(
        ExecutorLegalForm legalForm,
        string inn,
        string ogrn,
        string ownerName,
        DateTime submittedAtUtc)
    {
        if (Status != ExecutorVerificationStatus.Rejected)
        {
            throw new InvalidOperationException($"Only a rejected verification can be sent again; the verification is {Status}.");
        }

        if (!IsDigits(inn, 10, 12))
        {
            throw new ArgumentException("INN must contain 10 or 12 digits.", nameof(inn));
        }

        if (!IsDigits(ogrn, 13, 15))
        {
            throw new ArgumentException("OGRN must contain 13 or 15 digits.", nameof(ogrn));
        }

        if (string.IsNullOrWhiteSpace(ownerName))
        {
            throw new ArgumentException("Owner name cannot be empty.", nameof(ownerName));
        }

        LegalForm = legalForm;
        Inn = inn.Trim();
        Ogrn = ogrn.Trim();
        OwnerName = ownerName.Trim();
        Status = ExecutorVerificationStatus.Pending;
        RejectReason = null;
        SubmittedAtUtc = submittedAtUtc;
        UpdatedAtUtc = submittedAtUtc;
    }

    private static bool IsDigits(string value, params int[] lengths)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.All(char.IsAsciiDigit))
        {
            return false;
        }

        return lengths.Contains(value.Length);
    }

    /// <summary>Updated moment, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }
}
