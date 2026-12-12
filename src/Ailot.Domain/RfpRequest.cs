namespace Ailot.Domain;

/// <summary>State of an RFP request.</summary>
public enum RfpStatus
{
    /// <summary>Запрос сформирован, но не разослан.</summary>
    Draft,

    /// <summary>Запрос разослан исполнителям, КП принимаются.</summary>
    Sent,

    /// <summary>КП выбрано, запрос закрыт.</summary>
    Closed,
}

/// <summary>Invitation of an executor to the RFP request.</summary>
public sealed class RfpInvite
{
    /// <summary>Width of the <c>ExecutorName</c> column.</summary>
    public const int ExecutorNameMaxLength = 200;

    private RfpInvite()
    {
    }

    internal RfpInvite(Guid requestId, string executorName, DateTime invitedAtUtc)
    {
        Id = Guid.NewGuid();
        RequestId = requestId;
        ExecutorName = executorName.Trim();
        InvitedAtUtc = invitedAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Request the invitation belongs to.</summary>
    public Guid RequestId { get; private set; }

    /// <summary>Name of the invited executor.</summary>
    public string ExecutorName { get; private set; } = string.Empty;

    /// <summary>Moment the invitation was sent, UTC.</summary>
    public DateTime InvitedAtUtc { get; private set; }
}

/// <summary>Commercial proposal (КП) of an invited executor.</summary>
public sealed class RfpProposal
{
    /// <summary>Width of the <c>ExecutorName</c> column.</summary>
    public const int ExecutorNameMaxLength = 200;

    /// <summary>Width of the <c>Comment</c> column.</summary>
    public const int CommentMaxLength = 1000;

    private RfpProposal()
    {
    }

    internal RfpProposal(Guid requestId, string executorName, long priceKopecks, int days, string comment, DateTime createdAtUtc)
    {
        Id = Guid.NewGuid();
        RequestId = requestId;
        ExecutorName = executorName.Trim();
        PriceKopecks = priceKopecks;
        Days = days;
        Comment = comment.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Request the proposal belongs to.</summary>
    public Guid RequestId { get; private set; }

    /// <summary>Name of the executor who sent the proposal.</summary>
    public string ExecutorName { get; private set; } = string.Empty;

    /// <summary>Proposed price in kopecks.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Proposed term in days.</summary>
    public int Days { get; private set; }

    /// <summary>Comment of the proposal.</summary>
    public string Comment { get; private set; } = string.Empty;

    /// <summary>Moment the proposal was sent, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>
/// RFP request: the task is not matched automatically but sent to a list of executors, they answer with
/// commercial proposals and the customer compares them in one screen and accepts one. The money goes
/// through the usual pilot and escrow.
/// </summary>
public sealed class RfpRequest
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Kpi</c> column.</summary>
    public const int KpiMaxLength = 300;

    /// <summary>Width of the <c>CustomerName</c> column.</summary>
    public const int CustomerNameMaxLength = 300;

    private readonly List<RfpInvite> _invites = [];
    private readonly List<RfpProposal> _proposals = [];

    private RfpRequest()
    {
    }

    /// <summary>Creates the RFP request.</summary>
    public RfpRequest(string title, string kpi, string customerName, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("RFP title cannot be empty.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"RFP title cannot be longer than {TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(kpi))
        {
            throw new ArgumentException("RFP KPI cannot be empty.", nameof(kpi));
        }

        if (kpi.Length > KpiMaxLength)
        {
            throw new ArgumentException($"RFP KPI cannot be longer than {KpiMaxLength} characters.", nameof(kpi));
        }

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("RFP customer cannot be empty.", nameof(customerName));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Kpi = kpi.Trim();
        CustomerName = customerName.Trim();
        Status = RfpStatus.Draft;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the task.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Agreed KPI of the task.</summary>
    public string Kpi { get; private set; } = string.Empty;

    /// <summary>Customer who opened the RFP.</summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public RfpStatus Status { get; private set; }

    /// <summary>Invited executors.</summary>
    public IReadOnlyList<RfpInvite> Invites => _invites;

    /// <summary>Received commercial proposals.</summary>
    public IReadOnlyList<RfpProposal> Proposals => _proposals;

    /// <summary>Accepted proposal, if the request is closed.</summary>
    public Guid? AcceptedProposalId { get; private set; }

    /// <summary>Accepted proposal, if the request is closed.</summary>
    public RfpProposal? AcceptedProposal => AcceptedProposalId is null
        ? null
        : _proposals.FirstOrDefault(proposal => proposal.Id == AcceptedProposalId);

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Sends the request to the chosen executors.</summary>
    public IReadOnlyList<RfpInvite> Send(IReadOnlyList<string> executorNames, DateTime invitedAtUtc)
    {
        if (Status != RfpStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft request can be sent.");
        }

        var names = executorNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (names.Count == 0)
        {
            throw new ArgumentException("At least one executor must be invited.", nameof(executorNames));
        }

        if (names.Any(name => name.Length > RfpInvite.ExecutorNameMaxLength))
        {
            throw new ArgumentException("Executor name is too long.", nameof(executorNames));
        }

        var invites = names.Select(name => new RfpInvite(Id, name, invitedAtUtc)).ToList();
        _invites.AddRange(invites);
        Status = RfpStatus.Sent;
        UpdatedAtUtc = invitedAtUtc;
        return invites;
    }

    /// <summary>Adds the commercial proposal of an invited executor.</summary>
    public RfpProposal AddProposal(string executorName, long priceKopecks, int days, string comment, DateTime createdAtUtc)
    {
        if (Status != RfpStatus.Sent)
        {
            throw new InvalidOperationException("Proposals are accepted only for a sent RFP.");
        }

        if (string.IsNullOrWhiteSpace(executorName))
        {
            throw new ArgumentException("Proposal executor cannot be empty.", nameof(executorName));
        }

        var name = executorName.Trim();
        if (!_invites.Any(invite => string.Equals(invite.ExecutorName, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The executor was not invited to this RFP.");
        }

        if (_proposals.Any(proposal => string.Equals(proposal.ExecutorName, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The executor already sent a proposal to this RFP.");
        }

        if (priceKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceKopecks), "Proposal price must be positive.");
        }

        if (days is < 1 or > 365)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Proposal term must be between 1 and 365 days.");
        }

        if (comment.Length > RfpProposal.CommentMaxLength)
        {
            throw new ArgumentException($"Proposal comment cannot be longer than {RfpProposal.CommentMaxLength} characters.", nameof(comment));
        }

        var proposal = new RfpProposal(Id, name, priceKopecks, days, comment, createdAtUtc);
        _proposals.Add(proposal);
        UpdatedAtUtc = createdAtUtc;
        return proposal;
    }

    /// <summary>Accepts one proposal: the RFP is closed.</summary>
    public void Accept(Guid proposalId, DateTime updatedAtUtc)
    {
        if (Status != RfpStatus.Sent)
        {
            throw new InvalidOperationException("Only a sent RFP can be closed.");
        }

        var proposal = _proposals.FirstOrDefault(item => item.Id == proposalId)
            ?? throw new InvalidOperationException("The proposal does not belong to the RFP.");
        AcceptedProposalId = proposal.Id;
        Status = RfpStatus.Closed;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of the RFP state.</summary>
    public static string StatusLabel(RfpStatus status) => status switch
    {
        RfpStatus.Sent => "КП собираются",
        RfpStatus.Closed => "КП выбрано",
        _ => "черновик",
    };
}
