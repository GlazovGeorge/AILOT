namespace Ailot.Domain;

/// <summary>State of the money held by the platform for a pilot.</summary>
public enum EscrowStatus
{
    None,
    Held,
    Paid,
    Refunded,
    Dispute,
}

/// <summary>
/// One escrow record: the money a customer paid for a pilot, held by the platform until both sides
/// confirm the KPI, then paid to the executor with the platform commission or returned to the customer.
/// </summary>
public sealed class Escrow
{
    /// <summary>Width of the <c>ClientName</c> column.</summary>
    public const int ClientNameMaxLength = 300;

    private Escrow()
    {
    }

    /// <summary>Creates an escrow record in the <see cref="EscrowStatus.None"/> state.</summary>
    public Escrow(Guid? pilotId, string clientName, long amountKopecks, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(clientName))
        {
            throw new ArgumentException("Заказчик эскроу не может быть пустым.", nameof(clientName));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentException("Сумма эскроу должна быть положительной.", nameof(amountKopecks));
        }

        Id = Guid.NewGuid();
        PilotId = pilotId;
        ClientName = clientName.Trim();
        AmountKopecks = amountKopecks;
        Status = EscrowStatus.None;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Pilot the money belongs to, if any.</summary>
    public Guid? PilotId { get; private set; }

    /// <summary>Customer name as shown in the register.</summary>
    public string ClientName { get; private set; } = string.Empty;

    /// <summary>Held amount in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Current state.</summary>
    public EscrowStatus Status { get; private set; }

    /// <summary>Platform commission kept on payment, in kopecks.</summary>
    public long CommissionKopecks { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment the money was received, UTC.</summary>
    public DateTime? PaidAtUtc { get; private set; }

    /// <summary>Moment the money was paid out or returned, UTC.</summary>
    public DateTime? MovedAtUtc { get; private set; }

    /// <summary>The customer paid; the money is held by the platform.</summary>
    public void Hold(DateTime updatedAtUtc)
    {
        Status = EscrowStatus.Held;
        PaidAtUtc = updatedAtUtc;
    }

    /// <summary>Both sides confirmed the KPI; the executor is paid minus the commission.</summary>
    public void Pay(long commissionKopecks, DateTime updatedAtUtc)
    {
        if (!IsHeldOrDisputed())
        {
            throw new InvalidOperationException($"Only held money can be paid; the escrow is {Status}.");
        }

        if (commissionKopecks < 0 || commissionKopecks > AmountKopecks)
        {
            throw new ArgumentException("Комиссия должна быть в пределах суммы.", nameof(commissionKopecks));
        }

        CommissionKopecks = commissionKopecks;
        Status = EscrowStatus.Paid;
        MovedAtUtc = updatedAtUtc;
    }

    /// <summary>The KPI was not reached; the customer gets the money back without commission.</summary>
    public void Refund(DateTime updatedAtUtc)
    {
        if (Status is not (EscrowStatus.Held or EscrowStatus.Dispute))
        {
            throw new InvalidOperationException($"Only held money can be returned; the escrow is {Status}.");
        }

        Status = EscrowStatus.Refunded;
        MovedAtUtc = updatedAtUtc;
    }

    /// <summary>The sides disagree; the money stays held until the operator decides.</summary>
    public void Dispute(DateTime updatedAtUtc)
    {
        if (Status != EscrowStatus.Held)
        {
            throw new InvalidOperationException($"Only held money can be disputed; the escrow is {Status}.");
        }

        Status = EscrowStatus.Dispute;
    }

    private bool IsHeldOrDisputed() => Status is EscrowStatus.Held or EscrowStatus.Dispute;
}
