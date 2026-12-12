namespace Ailot.Domain.Tests;

public class ArbitrationTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Arbitrator_Constructor_ActiveWithZeroStats()
    {
        var arbitrator = new Arbitrator("Анна Лебедева", "KPI пилотов", NowUtc);

        Assert.NotEqual(Guid.Empty, arbitrator.Id);
        Assert.Equal(ArbitratorStatus.Active, arbitrator.Status);
        Assert.True(arbitrator.IsAvailable);
        Assert.Equal(0, arbitrator.CasesHandled);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Arbitrator_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Arbitrator(name, "KPI", NowUtc));
    }

    [Fact]
    public void Arbitrator_SetStatus_ChangesAvailability()
    {
        var arbitrator = new Arbitrator("Дмитрий Волков", "Интеграции", NowUtc);

        arbitrator.SetStatus(ArbitratorStatus.Suspended);

        Assert.False(arbitrator.IsAvailable);
    }

    [Fact]
    public void Arbitrator_RegisterDecision_UpdatesStatistics()
    {
        var arbitrator = new Arbitrator("Елена Морозова", "ИИ-ассистенты", NowUtc);

        arbitrator.RegisterDecision(ArbitrationVerdict.Customer);
        arbitrator.RegisterDecision(ArbitrationVerdict.Executor);
        arbitrator.RegisterDecision(ArbitrationVerdict.Customer);

        Assert.Equal(3, arbitrator.CasesHandled);
        Assert.Equal(2, arbitrator.DecisionsForCustomer);
        Assert.Equal(1, arbitrator.DecisionsForExecutor);
    }

    [Fact]
    public void DisputeArbitration_Assignment_Assigned()
    {
        var dispute = new DisputeArbitration(Guid.NewGuid(), Guid.NewGuid(), NowUtc);

        Assert.Equal(DisputeArbitrationStatus.Assigned, dispute.Status);
        Assert.Null(dispute.Verdict);
    }

    [Fact]
    public void DisputeArbitration_EmptyIds_Throw()
    {
        Assert.Throws<ArgumentException>(() => new DisputeArbitration(Guid.Empty, Guid.NewGuid(), NowUtc));
        Assert.Throws<ArgumentException>(() => new DisputeArbitration(Guid.NewGuid(), Guid.Empty, NowUtc));
    }

    [Fact]
    public void DisputeArbitration_Decide_ClosesDispute()
    {
        var dispute = new DisputeArbitration(Guid.NewGuid(), Guid.NewGuid(), NowUtc);

        dispute.Decide(ArbitrationVerdict.Executor, "KPI подтверждён протоколом", NowUtc.AddDays(1));

        Assert.Equal(DisputeArbitrationStatus.Decided, dispute.Status);
        Assert.Equal(ArbitrationVerdict.Executor, dispute.Verdict);
        Assert.Equal("KPI подтверждён протоколом", dispute.Comment);
        Assert.Equal(NowUtc.AddDays(1), dispute.DecidedAtUtc);
    }

    [Fact]
    public void DisputeArbitration_DecideTwice_Throws()
    {
        var dispute = new DisputeArbitration(Guid.NewGuid(), Guid.NewGuid(), NowUtc);
        dispute.Decide(ArbitrationVerdict.Customer, "Возврат", NowUtc);

        Assert.Throws<InvalidOperationException>(() => dispute.Decide(ArbitrationVerdict.Executor, "Повтор", NowUtc));
    }

    [Fact]
    public void DisputeArbitration_EmptyComment_Throws()
    {
        var dispute = new DisputeArbitration(Guid.NewGuid(), Guid.NewGuid(), NowUtc);

        Assert.Throws<ArgumentException>(() => dispute.Decide(ArbitrationVerdict.Customer, " ", NowUtc));
    }
}
