namespace Ailot.Domain.Tests;

public class TeamAssemblyTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static TeamAssembly Create(string title = "Внедрение") => new(title, NowUtc);

    private static IReadOnlyList<(string SellerName, string Role)> Members =>
    [
        ("Glazov AI", "интеграция"),
        ("NeuroFlow", "модель"),
    ];

    [Fact]
    public void Constructor_EmptyTeam()
    {
        var team = Create();

        Assert.NotEqual(Guid.Empty, team.Id);
        Assert.Empty(team.Members);
        Assert.Null(team.Lead);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => Create(title));
    }

    [Fact]
    public void Assemble_AddsLeadAndMembers()
    {
        var team = Create();

        var created = team.Assemble("DataCraft", Members, NowUtc.AddHours(1));

        Assert.Equal(3, created.Count);
        Assert.Equal(3, team.Members.Count);
        Assert.Equal("DataCraft", team.Lead?.SellerName);
        Assert.True(team.Lead?.IsLead);
        Assert.Equal("DataCraft", team.Members[0].SellerName);
    }

    [Fact]
    public void Assemble_WithoutMembers_Throws()
    {
        var team = Create();

        Assert.Throws<ArgumentException>(() => team.Assemble("DataCraft", [], NowUtc));
    }

    [Fact]
    public void Assemble_EmptyLead_Throws()
    {
        var team = Create();

        Assert.Throws<ArgumentException>(() => team.Assemble(" ", Members, NowUtc));
    }

    [Fact]
    public void Assemble_LeadAmongMembers_Throws()
    {
        var team = Create();
        var members = new (string SellerName, string Role)[] { ("DataCraft", "интеграция") };

        Assert.Throws<ArgumentException>(() => team.Assemble("DataCraft", members, NowUtc));
    }

    [Fact]
    public void Assemble_MemberWithoutRole_Throws()
    {
        var team = Create();
        var members = new (string SellerName, string Role)[] { ("Glazov AI", " ") };

        Assert.Throws<ArgumentException>(() => team.Assemble("DataCraft", members, NowUtc));
    }

    [Fact]
    public void Assemble_Twice_Throws()
    {
        var team = Create();
        team.Assemble("DataCraft", Members, NowUtc);

        Assert.Throws<InvalidOperationException>(() => team.Assemble("Другой", Members, NowUtc));
    }
}
