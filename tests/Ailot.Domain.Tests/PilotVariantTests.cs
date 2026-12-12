namespace Ailot.Domain.Tests;

public class PilotVariantTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static PilotVariant Create(
        string name = "A",
        decimal kpi = 92.4m,
        int sample = 1240,
        Guid? pilotId = null,
        string description = "текущий сценарий") =>
        new(pilotId ?? Guid.NewGuid(), name, description, kpi, sample, NowUtc);

    [Fact]
    public void Constructor_StoresVariant()
    {
        var variant = Create();

        Assert.NotEqual(Guid.Empty, variant.Id);
        Assert.Equal("A", variant.Name);
        Assert.Equal(92.4m, variant.KpiValue);
        Assert.Equal(1240, variant.SampleSize);
        Assert.Equal(NowUtc, variant.CreatedAtUtc);
    }

    [Fact]
    public void Constructor_EmptyPilot_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PilotVariant(Guid.Empty, "A", string.Empty, 1, 1, NowUtc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => Create(name: name));
    }

    [Fact]
    public void Constructor_TooLongName_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(name: new string('A', PilotVariant.NameMaxLength + 1)));
    }

    [Fact]
    public void Constructor_NegativeValue_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(kpi: -1));
    }

    [Fact]
    public void Constructor_NegativeSample_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(sample: -1));
    }

    [Fact]
    public void UpdateMeasurement_ChangesValues()
    {
        var variant = Create();

        variant.UpdateMeasurement(95.1m, 1500, NowUtc.AddHours(1));

        Assert.Equal(95.1m, variant.KpiValue);
        Assert.Equal(1500, variant.SampleSize);
        Assert.Equal(NowUtc.AddHours(1), variant.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateMeasurement_NegativeValue_Throws()
    {
        var variant = Create();

        Assert.Throws<ArgumentOutOfRangeException>(() => variant.UpdateMeasurement(-1, 10, NowUtc));
    }

    [Fact]
    public void Best_EmptyVariants_ReturnsNull()
    {
        Assert.Null(PilotVariant.Best([], KpiDirection.AtLeast));
    }

    [Fact]
    public void Best_AtLeast_ReturnsMaximum()
    {
        var variants = new[] { Create("A", 88), Create("B", 92.4m) };

        Assert.Equal("B", PilotVariant.Best(variants, KpiDirection.AtLeast)?.Name);
    }

    [Fact]
    public void Best_AtMost_ReturnsMinimum()
    {
        var variants = new[] { Create("A", 4.2m), Create("B", 3.1m) };

        Assert.Equal("B", PilotVariant.Best(variants, KpiDirection.AtMost)?.Name);
    }
}
