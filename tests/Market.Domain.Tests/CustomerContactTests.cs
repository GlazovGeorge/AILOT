namespace Market.Domain.Tests;

public class CustomerContactTests
{
    [Fact]
    public void Constructor_ValidData_CreatesContact()
    {
        var contact = new CustomerContact("Иван Иванов", "+7 900 000-00-00", "ivan@example.com", "Комментарий");

        Assert.Equal("Иван Иванов", contact.Name);
        Assert.Equal("+7 900 000-00-00", contact.Phone);
        Assert.Equal("ivan@example.com", contact.Email);
        Assert.Equal("Комментарий", contact.Comment);
    }

    [Fact]
    public void Constructor_EmptyComment_Allowed()
    {
        var contact = new CustomerContact("Иван Иванов", "+7 900 000-00-00", "ivan@example.com", "");

        Assert.Equal("", contact.Comment);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new CustomerContact(name, "+7 900 000-00-00", "ivan@example.com", ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyPhone_Throws(string phone)
    {
        Assert.Throws<ArgumentException>(() => new CustomerContact("Иван Иванов", phone, "ivan@example.com", ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyEmail_Throws(string email)
    {
        Assert.Throws<ArgumentException>(() => new CustomerContact("Иван Иванов", "+7 900 000-00-00", email, ""));
    }
}
