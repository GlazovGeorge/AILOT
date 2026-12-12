namespace Ailot.Domain.Tests;

public class RegionalOperatorTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Operator_Constructor_StoresFields()
    {
        var operatorItem = new RegionalOperator("Партнёр «Север»", "Москва", "видит свои сделки", NowUtc);

        Assert.NotEqual(Guid.Empty, operatorItem.Id);
        Assert.Equal("Партнёр «Север»", operatorItem.Name);
        Assert.Equal("Москва", operatorItem.Region);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Operator_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new RegionalOperator(name, "Москва", "права", NowUtc));
    }

    [Fact]
    public void Operator_EmptyRegion_Throws()
    {
        Assert.Throws<ArgumentException>(() => new RegionalOperator("Партнёр", " ", "права", NowUtc));
    }

    [Fact]
    public void Operator_EmptyPermissions_Throws()
    {
        Assert.Throws<ArgumentException>(() => new RegionalOperator("Партнёр", "Москва", " ", NowUtc));
    }

    [Fact]
    public void Deal_Constructor_StoresFields()
    {
        var operatorId = Guid.NewGuid();
        var deal = new OperatorDeal(operatorId, "Сделка", "ООО «Клиент»", 120_000_00, "Пилот идёт", NowUtc);

        Assert.Equal(operatorId, deal.OperatorId);
        Assert.Equal(120_000_00, deal.AmountKopecks);
        Assert.Equal("Пилот идёт", deal.Stage);
    }

    [Fact]
    public void Deal_EmptyOperator_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new OperatorDeal(Guid.Empty, "Сделка", "ООО «Клиент»", 100, "Новый лид", NowUtc));
    }

    [Fact]
    public void Deal_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new OperatorDeal(Guid.NewGuid(), "Сделка", "ООО «Клиент»", -1, "Новый лид", NowUtc));
    }
}
