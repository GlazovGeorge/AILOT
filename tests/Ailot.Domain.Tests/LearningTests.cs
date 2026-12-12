namespace Ailot.Domain.Tests;

public class LearningTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static LearningCourse Course(int lessons = 3) => new(
        "ai-sales",
        "ИИ в продажах",
        "Курс о пилотах",
        lessons,
        "AI-SALES",
        "Бейдж «ИИ в продажах»",
        "Продажи",
        NowUtc);

    [Fact]
    public void Course_Constructor_StoresFields()
    {
        var course = Course();

        Assert.NotEqual(Guid.Empty, course.Id);
        Assert.Equal("ai-sales", course.Code);
        Assert.Equal(3, course.LessonsCount);
        Assert.Equal("AI-SALES", course.BadgeCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Course_BadLessonCount_Throws(int lessons)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Course(lessons));
    }

    [Fact]
    public void Enrollment_CompleteLessons_IssuesBadge()
    {
        var course = Course(2);
        var enrollment = new CourseEnrollment(course.Id, "Иван Глазов", NowUtc);

        enrollment.CompleteLesson(course.LessonsCount, NowUtc.AddMinutes(1));
        Assert.False(enrollment.HasBadge);

        enrollment.CompleteLesson(course.LessonsCount, NowUtc.AddMinutes(2));
        Assert.True(enrollment.HasBadge);
        Assert.Equal(2, enrollment.LessonsDone);
    }

    [Fact]
    public void Enrollment_CompleteAfterFinish_KeepsProgress()
    {
        var enrollment = new CourseEnrollment(Guid.NewGuid(), "Иван Глазов", NowUtc);
        enrollment.CompleteLesson(2, NowUtc);
        enrollment.CompleteLesson(2, NowUtc);

        enrollment.CompleteLesson(2, NowUtc);

        Assert.Equal(2, enrollment.LessonsDone);
    }

    [Fact]
    public void Enrollment_EmptyLearner_Throws()
    {
        Assert.Throws<ArgumentException>(() => new CourseEnrollment(Guid.NewGuid(), " ", NowUtc));
    }

    [Fact]
    public void Enrollment_Reset_ClearsBadge()
    {
        var enrollment = new CourseEnrollment(Guid.NewGuid(), "Иван Глазов", NowUtc);
        enrollment.CompleteLesson(1, NowUtc);

        enrollment.Reset(NowUtc.AddHours(1));

        Assert.False(enrollment.HasBadge);
        Assert.Equal(0, enrollment.LessonsDone);
    }

    [Fact]
    public void SandboxTask_Constructor_StoresFields()
    {
        var task = new SandboxTask("t1", "ai-sales", 2, "support-tickets", "Сколько?", "12", 40, NowUtc);

        Assert.Equal("support-tickets", task.DatasetCode);
        Assert.Equal("12", task.ExpectedAnswer);
        Assert.Equal(2, task.LessonIndex);
    }

    [Fact]
    public void SandboxTask_BadRowCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SandboxTask("t1", "ai-sales", 1, "support-tickets", "Сколько?", "12", 0, NowUtc));
    }

    [Fact]
    public void SandboxAttempt_Constructor_StoresFields()
    {
        var taskId = Guid.NewGuid();
        var attempt = new SandboxAttempt(taskId, "Иван Глазов", "12", true, NowUtc);

        Assert.Equal(taskId, attempt.TaskId);
        Assert.True(attempt.IsCorrect);
    }
}

public class SandboxGraderTests
{
    [Theory]
    [InlineData("12", "12")]
    [InlineData("12", " 12 ")]
    [InlineData("10", "10%")]
    [InlineData("10", "10,0")]
    [InlineData("7.5", "7,5")]
    public void IsCorrect_NormalizedEqual_True(string expected, string answer)
    {
        Assert.True(Ailot.Infrastructure.Catalog.SandboxGrader.IsCorrect(expected, answer));
    }

    [Theory]
    [InlineData("12", "13")]
    [InlineData("12", "")]
    [InlineData("12", "двенадцать")]
    public void IsCorrect_Different_False(string expected, string answer)
    {
        Assert.False(Ailot.Infrastructure.Catalog.SandboxGrader.IsCorrect(expected, answer));
    }
}
