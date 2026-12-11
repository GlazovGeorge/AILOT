namespace Market.Domain.Tests;

public class ReviewTests
{
    [Fact]
    public void Constructor_ValidData_CreatesPendingReview()
    {
        var review = new Review(1, 2, "Покупатель Иван", "Отличный товар");

        Assert.Equal(ReviewStatus.Pending, review.Status);
        Assert.Equal("Покупатель Иван", review.AuthorName);
        Assert.Equal("Отличный товар", review.Text);
        Assert.Equal(2, review.CustomerId);
        Assert.Null(review.ModeratedAtUtc);
        Assert.Null(review.ModeratedByUserName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyAuthorName_Throws(string authorName)
    {
        Assert.Throws<ArgumentException>(() => new Review(1, 2, authorName, "Текст"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyText_Throws(string text)
    {
        Assert.Throws<ArgumentException>(() => new Review(1, 2, "Автор", text));
    }

    [Fact]
    public void Constructor_TextTooLong_Throws()
    {
        var text = new string('а', 2001);

        Assert.Throws<ArgumentException>(() => new Review(1, 2, "Автор", text));
    }

    [Fact]
    public void Constructor_TextAtMaxLength_Succeeds()
    {
        var text = new string('а', 2000);

        var review = new Review(1, 2, "Автор", text);

        Assert.Equal(text, review.Text);
    }

    [Fact]
    public void Publish_SetsStatusAndModerationSnapshot()
    {
        var review = new Review(1, 2, "Автор", "Текст");

        review.Publish("Владелец");

        Assert.Equal(ReviewStatus.Published, review.Status);
        Assert.Equal("Владелец", review.ModeratedByUserName);
        Assert.NotNull(review.ModeratedAtUtc);
    }

    [Fact]
    public void Hide_SetsStatusAndModerationSnapshot()
    {
        var review = new Review(1, 2, "Автор", "Текст");
        review.Publish("Владелец");

        review.Hide("Владелец");

        Assert.Equal(ReviewStatus.Hidden, review.Status);
        Assert.NotNull(review.ModeratedAtUtc);
    }

    [Fact]
    public void Anonymize_ReplacesAuthorNameAndClearsCustomerId()
    {
        var review = new Review(1, 2, "Настоящее Имя", "Текст");

        review.Anonymize();

        Assert.Equal("Покупатель", review.AuthorName);
        Assert.Null(review.CustomerId);
    }

    [Fact]
    public void Anonymize_KeepsTextAndStatus()
    {
        var review = new Review(1, 2, "Настоящее Имя", "Текст отзыва");
        review.Publish("Владелец");

        review.Anonymize();

        Assert.Equal("Текст отзыва", review.Text);
        Assert.Equal(ReviewStatus.Published, review.Status);
    }
}
