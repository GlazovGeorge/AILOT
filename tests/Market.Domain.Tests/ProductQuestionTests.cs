namespace Market.Domain.Tests;

public class ProductQuestionTests
{
    [Fact]
    public void Constructor_LoggedInCustomer_CreatesQuestion()
    {
        var question = new ProductQuestion(1, customerId: 5, "Покупатель", string.Empty, "Сколько весит?");

        Assert.Equal(1, question.ProductId);
        Assert.Equal(5, question.CustomerId);
        Assert.Equal("Покупатель", question.AuthorName);
        Assert.Equal("Сколько весит?", question.Text);
        Assert.False(question.IsAnswered);
    }

    [Fact]
    public void Constructor_Guest_RequiresEmail()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProductQuestion(1, customerId: null, "Гость", string.Empty, "Сколько весит?"));
    }

    [Fact]
    public void Constructor_GuestWithEmail_CreatesQuestion()
    {
        var question = new ProductQuestion(1, customerId: null, "Гость", "guest@example.test", "Сколько весит?");

        Assert.Null(question.CustomerId);
        Assert.Equal("guest@example.test", question.AuthorEmail);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            new ProductQuestion(1, customerId: 5, name, string.Empty, "Сколько весит?"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyText_Throws(string text)
    {
        Assert.Throws<ArgumentException>(() =>
            new ProductQuestion(1, customerId: 5, "Покупатель", string.Empty, text));
    }

    [Fact]
    public void Constructor_TextTooLong_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProductQuestion(1, customerId: 5, "Покупатель", string.Empty, new string('а', ProductQuestion.MaxTextLength + 1)));
    }

    [Fact]
    public void SetAnswer_ValidText_SetsAnswerAndTimestamp()
    {
        var question = new ProductQuestion(1, customerId: 5, "Покупатель", string.Empty, "Сколько весит?");

        question.SetAnswer("500 грамм.");

        Assert.Equal("500 грамм.", question.Answer);
        Assert.NotNull(question.AnsweredAtUtc);
        Assert.True(question.IsAnswered);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void SetAnswer_Empty_Throws(string answer)
    {
        var question = new ProductQuestion(1, customerId: 5, "Покупатель", string.Empty, "Сколько весит?");

        Assert.Throws<ArgumentException>(() => question.SetAnswer(answer));
    }
}
