namespace Market.Domain.Tests;

public class CustomerCompanyTests
{
    [Theory]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    public void Constructor_ValidInnLength_CreatesCompany(string inn)
    {
        var company = new CustomerCompany(1, "ООО Ромашка", inn);

        Assert.Equal(inn, company.Inn);
    }

    [Theory]
    [InlineData("123456789")]
    [InlineData("1234567890123")]
    [InlineData("123456789a")]
    [InlineData("")]
    public void Constructor_InvalidInn_Throws(string inn)
    {
        Assert.Throws<ArgumentException>(() => new CustomerCompany(1, "ООО Ромашка", inn));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new CustomerCompany(1, name, "1234567890"));
    }

    [Fact]
    public void UpdateDetails_ValidData_UpdatesFields()
    {
        var company = new CustomerCompany(1, "ООО Ромашка", "1234567890");

        company.UpdateDetails("ООО Ромашка-М", "123456789012");

        Assert.Equal("ООО Ромашка-М", company.Name);
        Assert.Equal("123456789012", company.Inn);
    }

    [Fact]
    public void UpdateDetails_InvalidInn_Throws()
    {
        var company = new CustomerCompany(1, "ООО Ромашка", "1234567890");

        Assert.Throws<ArgumentException>(() => company.UpdateDetails("ООО Ромашка", "123"));
    }
}
