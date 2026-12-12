namespace Ailot.Domain.Tests;

public class CommunityTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Guide_Constructor_StoresFields()
    {
        var guide = new GuideItem("brief", "Бриф", "Бриф", "Пять вопросов", "Текст", "бриф, KPI", NowUtc);

        Assert.NotEqual(Guid.Empty, guide.Id);
        Assert.Equal("Бриф", guide.Category);
        Assert.Contains("KPI", guide.Tags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Guide_EmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => new GuideItem("code", title, "cat", "summary", "body", string.Empty, NowUtc));
    }

    [Fact]
    public void Webinar_Constructor_StoresFields()
    {
        var webinar = new Webinar("Демо-день", "Команда", NowUtc.AddDays(3), "онлайн", 50, "https://meet.demo/x", "Описание", NowUtc);

        Assert.NotEqual(Guid.Empty, webinar.Id);
        Assert.Equal(50, webinar.Capacity);
        Assert.Equal(NowUtc.AddDays(3), webinar.StartsAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10001)]
    public void Webinar_BadCapacity_Throws(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Webinar("Демо", "Спикер", NowUtc, "онлайн", capacity, string.Empty, string.Empty, NowUtc));
    }

    [Fact]
    public void Registration_Constructor_StoresQuestion()
    {
        var webinarId = Guid.NewGuid();
        var registration = new WebinarRegistration(webinarId, "Иван", "ivan@demo.ru", "Как начать?", NowUtc);

        Assert.Equal(webinarId, registration.WebinarId);
        Assert.Equal("Как начать?", registration.Question);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Registration_BadEmail_Throws(string email)
    {
        Assert.Throws<ArgumentException>(() => new WebinarRegistration(Guid.NewGuid(), "Иван", email, string.Empty, NowUtc));
    }

    [Fact]
    public void Registration_EmptyName_Throws()
    {
        Assert.Throws<ArgumentException>(() => new WebinarRegistration(Guid.NewGuid(), " ", "ivan@demo.ru", string.Empty, NowUtc));
    }
}
