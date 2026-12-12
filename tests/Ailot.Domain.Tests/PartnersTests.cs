namespace Ailot.Domain.Tests;

public class PartnersTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Integrator_Constructor_StoresFields()
    {
        var integrator = new Integrator("Северный интегратор", "Москва", "Производство", "Внедрение", 4.6m, true, NowUtc);

        Assert.NotEqual(Guid.Empty, integrator.Id);
        Assert.Equal(4.6m, integrator.Rating);
        Assert.True(integrator.Verified);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(5.1)]
    public void Integrator_BadRating_Throws(double rating)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Integrator("И", "М", "П", "В", (decimal)rating, true, NowUtc));
    }

    [Fact]
    public void Link_Constructor_StoresFields()
    {
        var integratorId = Guid.NewGuid();
        var link = new IntegratorProduct(integratorId, 42, NowUtc);

        Assert.Equal(integratorId, link.IntegratorId);
        Assert.Equal(42, link.ProductId);
    }

    [Fact]
    public void Link_EmptyIntegrator_Throws()
    {
        Assert.Throws<ArgumentException>(() => new IntegratorProduct(Guid.Empty, 1, NowUtc));
    }

    [Fact]
    public void Partner_CodeAndCommission()
    {
        var partner = new PartnerConsultant("Алексей", "Компания", "Москва", "ref-alfa", 5, NowUtc);

        Assert.Equal("REF-ALFA", partner.Code);
        Assert.Equal(22_500_00, partner.Commission(450_000_00));
    }

    [Fact]
    public void Partner_BadPercent_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PartnerConsultant("А", "К", "М", "REF", 31, NowUtc));
    }

    [Theory]
    [InlineData("REF ALFA")]
    [InlineData("REF_ALFA")]
    public void Partner_BadCode_Throws(string code)
    {
        Assert.Throws<ArgumentException>(() => new PartnerConsultant("А", "К", "М", code, 5, NowUtc));
    }

    [Fact]
    public void Click_AndDeal_Constructors()
    {
        var partnerId = Guid.NewGuid();
        var click = new PartnerClick(partnerId, "REF-ALFA", "/catalog", NowUtc);
        var deal = new PartnerDeal(partnerId, 100_000_00, "Пилот", NowUtc);

        Assert.Equal("REF-ALFA", click.Code);
        Assert.Equal(100_000_00, deal.AmountKopecks);
    }

    [Fact]
    public void Deal_ZeroAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PartnerDeal(Guid.NewGuid(), 0, "Пилот", NowUtc));
    }
}
