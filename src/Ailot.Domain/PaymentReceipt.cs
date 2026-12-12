namespace Ailot.Domain;

/// <summary>How the customer paid for a pilot.</summary>
public enum PaymentMethod
{
    /// <summary>Оплата по счёту.</summary>
    Invoice,

    /// <summary>Система быстрых платежей (СБП).</summary>
    Sbp,

    /// <summary>Банковская карта.</summary>
    Card,
}

/// <summary>
/// Cash receipt registered when the pilot money is received. The platform is the merchant (decision
/// D-007): the receipt fixes the fact of payment for the customer and the platform register. No fiscal
/// registrar is connected in the prototype, so the fiscal data is simulated and marked as a demo one.
/// </summary>
public sealed class PaymentReceipt
{
    /// <summary>Width of the <c>Number</c> column.</summary>
    public const int NumberMaxLength = 40;

    /// <summary>Width of the <c>FiscalData</c> column.</summary>
    public const int FiscalDataMaxLength = 200;

    private PaymentReceipt()
    {
    }

    /// <summary>Registers the receipt of a held escrow.</summary>
    public PaymentReceipt(
        Guid escrowId,
        Guid? pilotId,
        long amountKopecks,
        PaymentMethod method,
        string number,
        string fiscalData,
        DateTime registeredAtUtc)
    {
        if (escrowId == Guid.Empty)
        {
            throw new ArgumentException("Receipt must belong to an escrow.", nameof(escrowId));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentException("Receipt amount must be positive.", nameof(amountKopecks));
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            throw new ArgumentException("Receipt number cannot be empty.", nameof(number));
        }

        if (number.Length > NumberMaxLength)
        {
            throw new ArgumentException($"Receipt number cannot be longer than {NumberMaxLength} characters.", nameof(number));
        }

        if (string.IsNullOrWhiteSpace(fiscalData))
        {
            throw new ArgumentException("Receipt fiscal data cannot be empty.", nameof(fiscalData));
        }

        if (fiscalData.Length > FiscalDataMaxLength)
        {
            throw new ArgumentException($"Receipt fiscal data cannot be longer than {FiscalDataMaxLength} characters.", nameof(fiscalData));
        }

        Id = Guid.NewGuid();
        EscrowId = escrowId;
        PilotId = pilotId;
        AmountKopecks = amountKopecks;
        Method = method;
        Number = number.Trim();
        FiscalData = fiscalData.Trim();
        RegisteredAtUtc = registeredAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Escrow the payment belongs to.</summary>
    public Guid EscrowId { get; private set; }

    /// <summary>Pilot the payment belongs to, if known.</summary>
    public Guid? PilotId { get; private set; }

    /// <summary>Paid amount in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>How the customer paid.</summary>
    public PaymentMethod Method { get; private set; }

    /// <summary>Receipt number kept by the platform.</summary>
    public string Number { get; private set; } = string.Empty;

    /// <summary>Fiscal data of the receipt (ФН, ФД, ФПД); simulated in the prototype.</summary>
    public string FiscalData { get; private set; } = string.Empty;

    /// <summary>Moment the payment was registered, UTC.</summary>
    public DateTime RegisteredAtUtc { get; private set; }
}

/// <summary>Numbering of cash receipts: unique per year, sortable.</summary>
public static class PaymentReceiptNumbering
{
    /// <summary>Builds the number: <c>PREFIX-ЧЕК-YYYY-NNNN</c>.</summary>
    public static string Format(string prefix, int year, int sequence)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new ArgumentException("Receipt number prefix cannot be empty.", nameof(prefix));
        }

        if (sequence <= 0)
        {
            throw new ArgumentException("Receipt sequence starts from one.", nameof(sequence));
        }

        return $"{prefix.Trim()}-ЧЕК-{year:D4}-{sequence:D4}";
    }
}
