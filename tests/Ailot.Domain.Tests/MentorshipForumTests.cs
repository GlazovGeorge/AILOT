namespace Ailot.Domain.Tests;

public class MentorshipForumTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Mentor_Constructor_StoresRate()
    {
        var mentor = new Mentor("Мария", "Методолог", "Опыт", "Производство", 600_000, true, NowUtc);

        Assert.NotEqual(Guid.Empty, mentor.Id);
        Assert.Equal(600_000, mentor.RatePerHourKopecks);
        Assert.True(mentor.Verified);
    }

    [Fact]
    public void Mentor_BadRate_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Mentor("Мария", "Методолог", "Опыт", "Производство", 0, true, NowUtc));
    }

    [Fact]
    public void Booking_PayAndCancel()
    {
        var booking = new MentorBooking(Guid.NewGuid(), "Команда «Первые»", NowUtc.AddDays(2), 600_000, NowUtc);

        booking.Pay(NowUtc.AddHours(1));
        Assert.Equal(MentorBookingStatus.Paid, booking.Status);

        booking.Cancel(NowUtc.AddHours(2));
        Assert.Equal(MentorBookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public void Booking_PayTwice_Throws()
    {
        var booking = new MentorBooking(Guid.NewGuid(), "Команда", NowUtc, 100, NowUtc);
        booking.Pay(NowUtc);

        Assert.Throws<InvalidOperationException>(() => booking.Pay(NowUtc));
    }

    [Fact]
    public void Question_Approve_ChangesStatus()
    {
        var question = new ForumQuestion("Как?", "Текст", "Поддержка", "Иван", NowUtc);

        Assert.Equal(ForumQuestionStatus.Pending, question.Status);
        question.Approve(NowUtc.AddMinutes(1));
        Assert.Equal(ForumQuestionStatus.Approved, question.Status);
    }

    [Fact]
    public void Question_ApproveTwice_Throws()
    {
        var question = new ForumQuestion("Как?", "Текст", "Поддержка", "Иван", NowUtc);
        question.Approve(NowUtc);

        Assert.Throws<InvalidOperationException>(() => question.Approve(NowUtc));
    }

    [Fact]
    public void Answer_MarkUseful_IncreasesVotes()
    {
        var answer = new ForumAnswer(Guid.NewGuid(), "Glazov AI", "Ответ", NowUtc);

        answer.MarkUseful();
        answer.MarkUseful();

        Assert.Equal(2, answer.UsefulVotes);
    }

    [Fact]
    public void Answer_EmptyBody_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ForumAnswer(Guid.NewGuid(), "Glazov AI", " ", NowUtc));
    }
}
