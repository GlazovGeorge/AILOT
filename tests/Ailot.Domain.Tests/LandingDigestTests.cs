namespace Ailot.Domain.Tests;

public class LandingDigestTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Experiment_Constructor_StoresVariants()
    {
        var experiment = new AbExperiment("Заголовок", "Вариант A", "Вариант B", AbExperimentKind.Landing, NowUtc);

        Assert.NotEqual(Guid.Empty, experiment.Id);
        Assert.Equal("Вариант A", experiment.VariantA);
        Assert.Equal(AbExperimentKind.Landing, experiment.Kind);
    }

    [Fact]
    public void Experiment_EmptyVariant_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new AbExperiment("Заголовок", " ", "Вариант B", AbExperimentKind.Landing, NowUtc));
    }

    [Fact]
    public void Event_VariantA_Accepted()
    {
        var experimentId = Guid.NewGuid();
        var abEvent = new AbEvent(experimentId, AbEvent.VariantA, AbEventKind.Conversion, NowUtc);

        Assert.Equal("A", abEvent.Variant);
        Assert.Equal(AbEventKind.Conversion, abEvent.Kind);
    }

    [Theory]
    [InlineData("C")]
    [InlineData("")]
    public void Event_BadVariant_Throws(string variant)
    {
        Assert.Throws<ArgumentException>(() => new AbEvent(Guid.NewGuid(), variant, AbEventKind.View, NowUtc));
    }

    [Fact]
    public void Subscriber_UnsubscribeAndResubscribe()
    {
        var subscriber = new DigestSubscriber("buyer@demo.ru", "Производство", NowUtc);

        subscriber.Unsubscribe(NowUtc.AddHours(1));
        Assert.False(subscriber.IsActive);
        Assert.NotNull(subscriber.UnsubscribedAtUtc);

        subscriber.Resubscribe(NowUtc.AddHours(2));
        Assert.True(subscriber.IsActive);
        Assert.Null(subscriber.UnsubscribedAtUtc);
    }

    [Fact]
    public void Subscriber_UnsubscribeTwice_Throws()
    {
        var subscriber = new DigestSubscriber("buyer@demo.ru", "Производство", NowUtc);
        subscriber.Unsubscribe(NowUtc);

        Assert.Throws<InvalidOperationException>(() => subscriber.Unsubscribe(NowUtc));
    }

    [Fact]
    public void Subscriber_BadEmail_Throws()
    {
        Assert.Throws<ArgumentException>(() => new DigestSubscriber("not-an-email", "Производство", NowUtc));
    }

    [Fact]
    public void Issue_Constructor_StoresRecipients()
    {
        var issue = new DigestIssue("Дайджест", "Производство", "Контент", 2, NowUtc);

        Assert.Equal(2, issue.Recipients);
        Assert.Equal("Контент", issue.Content);
    }

    [Fact]
    public void Issue_NegativeRecipients_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new DigestIssue("Дайджест", "Производство", "Контент", -1, NowUtc));
    }
}
