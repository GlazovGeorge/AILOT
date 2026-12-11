namespace Market.Domain.Tests;

public class ReferralProgramTests
{
    private const string Code = "abcdefghij0123456789";

    [Fact]
    public void Constructor_ValidData_CreatesActiveProgram()
    {
        var program = new ReferralProgram("  Блогер  ", Code, "соль", 30, null, null, null, DateTime.UtcNow);

        Assert.True(program.IsActive);
        Assert.Equal("Блогер", program.Name);
        Assert.Equal(30, program.AttributionDays);
        Assert.Equal(string.Empty, program.Comment);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("ABCDEFGHIJ0123456789")]
    [InlineData("abcdefghij-123456789")]
    public void Constructor_BadCode_Throws(string code)
    {
        Assert.Throws<ArgumentException>(() =>
            new ReferralProgram("Программа", code, "соль", 30, null, null, null, DateTime.UtcNow));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void Constructor_AttributionDaysOutOfRange_Throws(int days)
    {
        Assert.Throws<ArgumentException>(() =>
            new ReferralProgram("Программа", Code, "соль", days, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_EndNotAfterStart_Throws()
    {
        var at = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

        Assert.Throws<ArgumentException>(() =>
            new ReferralProgram("Программа", Code, "соль", 30, at, at, null, DateTime.UtcNow));
    }

    [Fact]
    public void IsOpenAt_RespectsActivityAndPeriod()
    {
        var from = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var program = new ReferralProgram("Программа", Code, "соль", 30, from, to, null, DateTime.UtcNow);

        Assert.False(program.IsOpenAt(from.AddSeconds(-1)));
        Assert.True(program.IsOpenAt(from));
        Assert.False(program.IsOpenAt(to));

        program.Deactivate();
        Assert.False(program.IsOpenAt(from.AddDays(1)));
    }

    [Fact]
    public void ReissueCode_NewCode_ReplacesCode()
    {
        var program = new ReferralProgram("Программа", Code, "соль", 30, null, null, null, DateTime.UtcNow);

        program.ReissueCode("zyxwvutsrq9876543210");

        Assert.Equal("zyxwvutsrq9876543210", program.Code);
    }

    [Fact]
    public void ReissueCode_SameCode_Throws()
    {
        var program = new ReferralProgram("Программа", Code, "соль", 30, null, null, null, DateTime.UtcNow);

        Assert.Throws<ArgumentException>(() => program.ReissueCode(Code));
    }

    [Fact]
    public void Customer_AttributeReferral_KeepsFirstProgram()
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        customer.AttributeReferral(1);
        customer.AttributeReferral(2);

        Assert.Equal(1, customer.ReferralProgramId);
    }

    [Fact]
    public void Seller_AttributeReferral_KeepsFirstProgram()
    {
        var seller = Seller.Register(Slug.Create("referral-seller"), "Продавец", "Описание", "user-1");

        seller.AttributeReferral(5);
        seller.AttributeReferral(6);

        Assert.Equal(5, seller.ReferralProgramId);
    }
}
