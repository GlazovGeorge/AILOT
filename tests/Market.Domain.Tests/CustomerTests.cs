namespace Market.Domain.Tests;

public class CustomerTests
{
    [Fact]
    public void Constructor_ValidData_CreatesActiveCustomer()
    {
        var customer = new Customer("Иван Иванов", "Ivan@Example.com", "+7 (900) 000-00-00", "Комментарий");

        Assert.Equal(CustomerStatus.Active, customer.Status);
        Assert.Null(customer.ConsentAtUtc);
        Assert.Null(customer.ConsentBasis);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Customer(name, "ivan@example.com", null, null));
    }

    [Fact]
    public void Constructor_NormalizesEmailToLowerCase()
    {
        var customer = new Customer("Иван Иванов", "Ivan@Example.COM", null, null);

        Assert.Equal("ivan@example.com", customer.NormalizedEmail);
        Assert.Equal("Ivan@Example.COM", customer.Email);
    }

    [Fact]
    public void Constructor_NormalizesPhoneToDigitsOnly()
    {
        var customer = new Customer("Иван Иванов", null, "+7 (900) 000-00-00", null);

        Assert.Equal("79000000000", customer.NormalizedPhone);
        Assert.Equal("+7 (900) 000-00-00", customer.Phone);
    }

    [Fact]
    public void Constructor_NoContact_NormalizedValuesAreNull()
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        Assert.Null(customer.NormalizedEmail);
        Assert.Null(customer.NormalizedPhone);
    }

    [Fact]
    public void SetConsent_ValidBasis_SetsBothFields()
    {
        var customer = new Customer("Иван Иванов", null, null, null);
        var moment = DateTime.UtcNow;

        customer.SetConsent(moment, "Оформление заказа №1000");

        Assert.Equal(moment, customer.ConsentAtUtc);
        Assert.Equal("Оформление заказа №1000", customer.ConsentBasis);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void SetConsent_EmptyBasis_Throws(string basis)
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        Assert.Throws<ArgumentException>(() => customer.SetConsent(DateTime.UtcNow, basis));
    }

    [Fact]
    public void Archive_ThenActivate_RoundTripsStatus()
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        customer.Archive();
        Assert.Equal(CustomerStatus.Archived, customer.Status);

        customer.Activate();
        Assert.Equal(CustomerStatus.Active, customer.Status);
    }

    [Fact]
    public void UpdateProfile_ValidData_UpdatesFieldsAndRenormalizes()
    {
        var customer = new Customer("Иван Иванов", "old@example.com", null, null);

        customer.UpdateProfile("Пётр Петров", "New@Example.com", "8 900 111-22-33", "новый комментарий");

        Assert.Equal("Пётр Петров", customer.Name);
        Assert.Equal("new@example.com", customer.NormalizedEmail);
        Assert.Equal("89001112233", customer.NormalizedPhone);
        Assert.Equal("новый комментарий", customer.Comment);
    }

    [Fact]
    public void Block_ActiveCustomer_BecomesBlockedWithReasonAndMoment()
    {
        var customer = new Customer("Иван Иванов", null, null, null);
        var at = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);

        customer.Block("  мошенничество с оплатой  ", at);

        Assert.Equal(CustomerStatus.Blocked, customer.Status);
        Assert.Equal("мошенничество с оплатой", customer.BlockReason);
        Assert.Equal(at, customer.BlockedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Block_EmptyReason_ThrowsAndKeepsActive(string reason)
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        Assert.Throws<ArgumentException>(() => customer.Block(reason, DateTime.UtcNow));
        Assert.Equal(CustomerStatus.Active, customer.Status);
        Assert.Null(customer.BlockReason);
    }

    [Fact]
    public void Block_ReasonLongerThanLimit_Throws()
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        Assert.Throws<ArgumentException>(() =>
            customer.Block(new string('я', Customer.BlockReasonMaxLength + 1), DateTime.UtcNow));
        Assert.Equal(CustomerStatus.Active, customer.Status);
    }

    [Fact]
    public void Block_AlreadyBlocked_Throws()
    {
        var customer = new Customer("Иван Иванов", null, null, null);
        customer.Block("первая причина", DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() => customer.Block("вторая причина", DateTime.UtcNow));
        Assert.Equal("первая причина", customer.BlockReason);
    }

    [Fact]
    public void Block_ArchivedCustomer_Throws()
    {
        var customer = new Customer("Иван Иванов", null, null, null);
        customer.Archive();

        Assert.Throws<InvalidOperationException>(() => customer.Block("причина", DateTime.UtcNow));
        Assert.Equal(CustomerStatus.Archived, customer.Status);
    }

    [Fact]
    public void Unblock_BlockedCustomer_BecomesActiveAndClearsReason()
    {
        var customer = new Customer("Иван Иванов", null, null, null);
        customer.Block("причина", DateTime.UtcNow);

        customer.Unblock();

        Assert.Equal(CustomerStatus.Active, customer.Status);
        Assert.Null(customer.BlockReason);
        Assert.Null(customer.BlockedAtUtc);
    }

    [Fact]
    public void Unblock_ActiveCustomer_Throws()
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        Assert.Throws<InvalidOperationException>(() => customer.Unblock());
    }

    [Fact]
    public void MarkDocumentsChecked_KeepsStatusAndSurvivesBlock()
    {
        var customer = new Customer("Иван Иванов", null, null, null);
        var at = new DateTime(2026, 10, 2, 9, 30, 0, DateTimeKind.Utc);

        customer.MarkDocumentsChecked(" паспорт ", at, "Владелец");
        customer.Block("причина", DateTime.UtcNow);

        // Проверка и блокировка независимы: блокировка не стирает факт проверки.
        Assert.Equal(CustomerStatus.Blocked, customer.Status);
        Assert.Equal("паспорт", customer.DocumentCheckType);
        Assert.Equal(at, customer.DocumentCheckAtUtc);
        Assert.Equal("Владелец", customer.DocumentCheckByUserName);
    }

    [Theory]
    [InlineData("", "Владелец")]
    [InlineData("паспорт", " ")]
    public void MarkDocumentsChecked_EmptyTypeOrAuthor_Throws(string type, string author)
    {
        var customer = new Customer("Иван Иванов", null, null, null);

        Assert.Throws<ArgumentException>(() => customer.MarkDocumentsChecked(type, DateTime.UtcNow, author));
        Assert.Null(customer.DocumentCheckAtUtc);
    }
}
