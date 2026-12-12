namespace Ailot.Domain;

/// <summary>One member of an assembled team: the executor and its role in the task.</summary>
public sealed class TeamMember
{
    /// <summary>Width of the <c>SellerName</c> column.</summary>
    public const int SellerNameMaxLength = 200;

    /// <summary>Width of the <c>Role</c> column.</summary>
    public const int RoleMaxLength = 200;

    private TeamMember()
    {
    }

    internal TeamMember(Guid teamId, string sellerName, string role, bool isLead)
    {
        Id = Guid.NewGuid();
        TeamId = teamId;
        SellerName = sellerName.Trim();
        Role = role.Trim();
        IsLead = isLead;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Team the member belongs to.</summary>
    public Guid TeamId { get; private set; }

    /// <summary>Name of the executor.</summary>
    public string SellerName { get; private set; } = string.Empty;

    /// <summary>Role of the executor in the task.</summary>
    public string Role { get; private set; } = string.Empty;

    /// <summary>True for the lead who signs the single contract and answers for the whole task.</summary>
    public bool IsLead { get; private set; }
}

/// <summary>
/// Assembled team for a task: several executors work under one contract, the lead executor signs it and
/// answers for the result of the whole task to the customer.
/// </summary>
public sealed class TeamAssembly
{
    /// <summary>Width of the <c>TaskTitle</c> column.</summary>
    public const int TaskTitleMaxLength = 200;

    private readonly List<TeamMember> _members = [];

    private TeamAssembly()
    {
    }

    /// <summary>Creates the team for the task.</summary>
    public TeamAssembly(string taskTitle, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(taskTitle))
        {
            throw new ArgumentException("Task title cannot be empty.", nameof(taskTitle));
        }

        if (taskTitle.Length > TaskTitleMaxLength)
        {
            throw new ArgumentException($"Task title cannot be longer than {TaskTitleMaxLength} characters.", nameof(taskTitle));
        }

        Id = Guid.NewGuid();
        TaskTitle = taskTitle.Trim();
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the task the team works on.</summary>
    public string TaskTitle { get; private set; } = string.Empty;

    /// <summary>Members of the team, the lead first.</summary>
    public IReadOnlyList<TeamMember> Members => _members.OrderByDescending(member => member.IsLead).ToList();

    /// <summary>Lead executor of the team, if assigned.</summary>
    public TeamMember? Lead => _members.FirstOrDefault(member => member.IsLead);

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Assigns the lead and the executors of the team: the lead signs the single contract and answers for
    /// the whole task, the others are responsible for their part.
    /// </summary>
    public IReadOnlyList<TeamMember> Assemble(string leadSellerName, IReadOnlyList<(string SellerName, string Role)> members, DateTime updatedAtUtc)
    {
        if (_members.Count > 0)
        {
            throw new InvalidOperationException("The team is already assembled.");
        }

        if (string.IsNullOrWhiteSpace(leadSellerName))
        {
            throw new ArgumentException("Team lead cannot be empty.", nameof(leadSellerName));
        }

        if (leadSellerName.Length > TeamMember.SellerNameMaxLength)
        {
            throw new ArgumentException($"Seller name cannot be longer than {TeamMember.SellerNameMaxLength} characters.", nameof(leadSellerName));
        }

        if (members.Count < 1)
        {
            throw new ArgumentException("The team needs at least one member besides the lead.", nameof(members));
        }

        var created = new List<TeamMember>();
        if (members.Any(member => string.Equals(member.SellerName, leadSellerName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("The lead cannot be listed twice.", nameof(members));
        }

        if (members.Any(member => string.IsNullOrWhiteSpace(member.SellerName)
            || string.IsNullOrWhiteSpace(member.Role)
            || member.SellerName.Length > TeamMember.SellerNameMaxLength
            || member.Role.Length > TeamMember.RoleMaxLength))
        {
            throw new ArgumentException("Every member needs a name and a role within the length limits.", nameof(members));
        }

        var lead = new TeamMember(Id, leadSellerName, "ответственный за договор и результат", isLead: true);
        _members.Add(lead);
        created.Add(lead);
        foreach (var member in members)
        {
            var createdMember = new TeamMember(Id, member.SellerName, member.Role, isLead: false);
            _members.Add(createdMember);
            created.Add(createdMember);
        }

        UpdatedAtUtc = updatedAtUtc;
        return created;
    }
}
