namespace Ailot.Domain.Tests;

public class ComplianceTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static ComplianceRequirement Requirement() =>
        new("152-STORAGE", "Хранение ПДн в РФ", "152-ФЗ", "Данные хранятся на территории России.", string.Empty, NowUtc);

    [Fact]
    public void Requirement_Constructor_StoresFields()
    {
        var requirement = Requirement();

        Assert.NotEqual(Guid.Empty, requirement.Id);
        Assert.Equal("152-STORAGE", requirement.Code);
        Assert.Equal("152-ФЗ", requirement.Regulator);
        Assert.Equal(NowUtc, requirement.CreatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Requirement_EmptyCode_Throws(string code)
    {
        Assert.Throws<ArgumentException>(() => new ComplianceRequirement(code, "Title", "152-ФЗ", "Text", string.Empty, NowUtc));
    }

    [Fact]
    public void Requirement_EmptyTitle_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ComplianceRequirement("CODE", " ", "152-ФЗ", "Text", string.Empty, NowUtc));
    }

    [Fact]
    public void Requirement_EmptyRegulator_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ComplianceRequirement("CODE", "Title", " ", "Text", string.Empty, NowUtc));
    }

    [Fact]
    public void ProductCompliance_Constructor_UnknownStatus()
    {
        var link = new ProductCompliance(99, Guid.NewGuid(), NowUtc);

        Assert.Equal(ComplianceStatus.Unknown, link.Status);
    }

    [Fact]
    public void ProductCompliance_EmptyProduct_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ProductCompliance(0, Guid.NewGuid(), NowUtc));
    }

    [Fact]
    public void ProductCompliance_SetStatus_Updates()
    {
        var link = new ProductCompliance(99, Guid.NewGuid(), NowUtc);

        link.SetStatus(ComplianceStatus.Compliant, NowUtc.AddHours(1));

        Assert.Equal(ComplianceStatus.Compliant, link.Status);
        Assert.Equal(NowUtc.AddHours(1), link.UpdatedAtUtc);
    }

    [Fact]
    public void StatusLabel_Labels()
    {
        Assert.Equal("соответствует", ComplianceRequirement.StatusLabel(ComplianceStatus.Compliant));
        Assert.Equal("частично", ComplianceRequirement.StatusLabel(ComplianceStatus.Partial));
        Assert.Equal("не соответствует", ComplianceRequirement.StatusLabel(ComplianceStatus.NotCompliant));
        Assert.Equal("не проверено", ComplianceRequirement.StatusLabel(ComplianceStatus.Unknown));
    }
}
