namespace Ailot.Domain.Tests;

public class RfpRequestTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static RfpRequest Create(string title = "Задача", string kpi = "KPI", string customer = "ООО «Ромашка»") =>
        new(title, kpi, customer, NowUtc);

    [Fact]
    public void Constructor_DraftRequest()
    {
        var request = Create();

        Assert.NotEqual(Guid.Empty, request.Id);
        Assert.Equal(RfpStatus.Draft, request.Status);
        Assert.Empty(request.Invites);
        Assert.Empty(request.Proposals);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => Create(title: title));
    }

    [Fact]
    public void Send_Draft_AddsInvitesAndSetsSent()
    {
        var request = Create();

        request.Send(["Glazov AI", "DataCraft"], NowUtc);

        Assert.Equal(RfpStatus.Sent, request.Status);
        Assert.Equal(2, request.Invites.Count);
    }

    [Fact]
    public void Send_WithoutInvites_Throws()
    {
        var request = Create();

        Assert.Throws<ArgumentException>(() => request.Send([], NowUtc));
    }

    [Fact]
    public void Send_Twice_Throws()
    {
        var request = Create();
        request.Send(["Glazov AI"], NowUtc);

        Assert.Throws<InvalidOperationException>(() => request.Send(["DataCraft"], NowUtc));
    }

    [Fact]
    public void AddProposal_Invited_SavesProposal()
    {
        var request = Create();
        request.Send(["Glazov AI"], NowUtc);

        var proposal = request.AddProposal("Glazov AI", 220_000_00, 21, "Есть опыт", NowUtc);

        Assert.Single(request.Proposals);
        Assert.Equal(220_000_00, proposal.PriceKopecks);
        Assert.Equal(21, proposal.Days);
    }

    [Fact]
    public void AddProposal_NotInvited_Throws()
    {
        var request = Create();
        request.Send(["Glazov AI"], NowUtc);

        Assert.Throws<InvalidOperationException>(() =>
            request.AddProposal("Чужой", 100_000_00, 21, "КП", NowUtc));
    }

    [Fact]
    public void AddProposal_Duplicate_Throws()
    {
        var request = Create();
        request.Send(["Glazov AI"], NowUtc);
        request.AddProposal("Glazov AI", 220_000_00, 21, "Есть опыт", NowUtc);

        Assert.Throws<InvalidOperationException>(() =>
            request.AddProposal("Glazov AI", 210_000_00, 20, "Ещё КП", NowUtc));
    }

    [Fact]
    public void Accept_ClosesWithProposal()
    {
        var request = Create();
        request.Send(["Glazov AI"], NowUtc);
        var proposal = request.AddProposal("Glazov AI", 220_000_00, 21, "Есть опыт", NowUtc);

        request.Accept(proposal.Id, NowUtc.AddDays(1));

        Assert.Equal(RfpStatus.Closed, request.Status);
        Assert.Equal(proposal.Id, request.AcceptedProposal?.Id);
    }

    [Fact]
    public void Accept_ForeignProposal_Throws()
    {
        var request = Create();
        request.Send(["Glazov AI"], NowUtc);

        Assert.Throws<InvalidOperationException>(() => request.Accept(Guid.NewGuid(), NowUtc));
    }

    [Fact]
    public void StatusLabel_Labels()
    {
        Assert.Equal("КП собираются", RfpRequest.StatusLabel(RfpStatus.Sent));
        Assert.Equal("КП выбрано", RfpRequest.StatusLabel(RfpStatus.Closed));
        Assert.Equal("черновик", RfpRequest.StatusLabel(RfpStatus.Draft));
    }
}
