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

    private readonly List<EscrowMilestone> _milestones = [];

    /// <summary>Milestones of the escrow in plan order; empty until the money is split into milestones.</summary>
    public IReadOnlyList<EscrowMilestone> Milestones => _milestones;

    /// <summary>True when the held money is split into milestones.</summary>
    public bool HasMilestones => _milestones.Count > 0;

    /// <summary>Amount already paid out by milestones, in kopecks.</summary>
    public long PaidMilestonesKopecks => _milestones
        .Where(m => m.Status == EscrowMilestoneStatus.Paid)
        .Sum(m => m.AmountKopecks);

    /// <summary>
    /// Splits the held money into milestones with the given shares (percent, in total 100). The last
    /// milestone takes the rounding remainder so the milestones always add up to the escrow amount.
    /// Returns the created milestones: a caller that persists the escrow must add them to the store
    /// explicitly, because change tracking cannot tell a milestone created in memory from a stored one.
    /// </summary>
    public IReadOnlyList<EscrowMilestone> PlanMilestones(IReadOnlyList<(string Title, int Percent)> plan)
    {
        if (Status != EscrowStatus.Held)
        {
            throw new InvalidOperationException($"Only held money can be split into milestones; the escrow is {Status}.");
        }

        if (_milestones.Count > 0)
        {
            throw new InvalidOperationException("The escrow already has a milestone plan.");
        }

        if (plan.Count == 0)
        {
            throw new ArgumentException("A milestone plan needs at least one milestone.", nameof(plan));
        }

        if (plan.Any(m => m.Percent <= 0 || string.IsNullOrWhiteSpace(m.Title)))
        {
            throw new ArgumentException("Every milestone needs a title and a positive share.", nameof(plan));
        }

        if (plan.Sum(m => m.Percent) != 100)
        {
            throw new ArgumentException("Milestone shares must add up to 100 percent.", nameof(plan));
        }

        var remaining = AmountKopecks;
        var created = new List<EscrowMilestone>(plan.Count);
        for (var i = 0; i < plan.Count; i++)
        {
            var amount = i == plan.Count - 1
                ? remaining
                : AmountKopecks * plan[i].Percent / 100;
            remaining -= amount;
            var milestone = new EscrowMilestone(Id, i + 1, plan[i].Title, amount);
            _milestones.Add(milestone);
            created.Add(milestone);
        }

        return created;
    }

    /// <summary>Unlocks the first milestone that is still pending.</summary>
    public EscrowMilestone UnlockNextMilestone(DateTime updatedAtUtc)
    {
        if (!IsHeldOrDisputed())
        {
            throw new InvalidOperationException($"Only held money has milestones; the escrow is {Status}.");
        }

        var next = _milestones.FirstOrDefault(m => m.Status == EscrowMilestoneStatus.Pending)
            ?? throw new InvalidOperationException("There is no pending milestone to unlock.");

        if (_milestones.Any(m => m.Sequence < next.Sequence && m.Status != EscrowMilestoneStatus.Paid))
        {
            throw new InvalidOperationException("A previous milestone is not paid yet; milestones are unlocked in order.");
        }

        next.Unlock(updatedAtUtc);
        return next;
    }

    /// <summary>
    /// Pays the first unlocked milestone separately; when the last milestone is paid the escrow is
    /// closed as paid with the platform commission.
    /// </summary>
    public void PayNextMilestone(long commissionKopecks, DateTime updatedAtUtc)
    {
        if (!IsHeldOrDisputed())
        {
            throw new InvalidOperationException($"Only held money has milestones; the escrow is {Status}.");
        }

        var next = _milestones.FirstOrDefault(m => m.Status == EscrowMilestoneStatus.Unlocked)
            ?? throw new InvalidOperationException("There is no unlocked milestone to pay.");

        next.Pay(updatedAtUtc);

        if (_milestones.All(m => m.Status == EscrowMilestoneStatus.Paid))
        {
            Pay(commissionKopecks, updatedAtUtc);
        }
    }

    private Escrow()
    {
    }

    /// <summary>Attaches an escrow created without a pilot to the pilot it pays for.</summary>
    public void LinkPilot(Guid pilotId)
    {
        if (pilotId == Guid.Empty)
        {
            throw new ArgumentException("Pilot identifier cannot be empty.", nameof(pilotId));
        }

        if (PilotId is not null)
        {
            throw new InvalidOperationException("The escrow is already attached to a pilot.");
        }

        if (Status is not (EscrowStatus.None or EscrowStatus.Held))
        {
            throw new InvalidOperationException($"Only money that is not moved yet can be attached to a pilot; the escrow is {Status}.");
        }

        PilotId = pilotId;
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

    /// <summary>
    /// Клиентская запись, которой принадлежат деньги, — <c>null</c>, пока связь не установлена.
    /// Текст <see cref="ClientName"/> остаётся снимком и не переписывается при привязке.
    /// </summary>
    public int? CustomerId { get; private set; }

    /// <summary>Навигация к клиентской записи; <c>null</c>, пока связь не установлена.</summary>
    public Customer? Customer { get; private set; }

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

    /// <summary>How the customer paid, once the money is held.</summary>
    public PaymentMethod PaymentMethod { get; private set; }
    /// <summary>The customer paid; the money is held by the platform.</summary>
    public void Hold(DateTime updatedAtUtc) => Hold(updatedAtUtc, PaymentMethod.Invoice);

    /// <summary>The customer paid by the given method; the money is held by the platform.</summary>
    public void Hold(DateTime updatedAtUtc, PaymentMethod method)
    {
        Status = EscrowStatus.Held;
        PaidAtUtc = updatedAtUtc;
        PaymentMethod = method;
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

    /// <summary>
    /// Привязывает эскроу к клиентской записи: заказчик видит свой пилот и деньги через связь, а не
    /// через совпадение текста. Снимок <see cref="ClientName"/> не меняется — привязка может быть
    /// исправлена, история регистра остаётся прежней. Повторная привязка к тому же клиенту
    /// допустима (идемпотентный сид), к другому — нет: чужой заказчик у денег не появляется.
    /// </summary>
    /// <exception cref="ArgumentNullException">Клиент не указан.</exception>
    /// <exception cref="ArgumentException">Клиентская запись ещё не сохранена (нет идентификатора).</exception>
    /// <exception cref="InvalidOperationException">Эскроу уже привязан к другому клиенту.</exception>
    public void AttachCustomer(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        if (customer.Id <= 0)
        {
            throw new ArgumentException("Клиентская запись должна быть сохранена до привязки эскроу.", nameof(customer));
        }

        if (CustomerId is not null && CustomerId != customer.Id)
        {
            throw new InvalidOperationException("Эскроу уже привязан к другому клиенту.");
        }

        CustomerId = customer.Id;
        Customer = customer;
    }

    private bool IsHeldOrDisputed() => Status is EscrowStatus.Held or EscrowStatus.Dispute;
}
