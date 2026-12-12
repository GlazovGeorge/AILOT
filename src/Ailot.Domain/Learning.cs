namespace Ailot.Domain;

/// <summary>Micro-course of the platform: a short learning track of the young specialists.</summary>
public sealed class LearningCourse
{
    /// <summary>Width of the <c>Code</c> column.</summary>
    public const int CodeMaxLength = 40;

    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Description</c> column.</summary>
    public const int DescriptionMaxLength = 1000;

    /// <summary>Width of the <c>BadgeCode</c> column.</summary>
    public const int BadgeCodeMaxLength = 40;

    /// <summary>Width of the <c>BadgeTitle</c> column.</summary>
    public const int BadgeTitleMaxLength = 200;

    /// <summary>Width of the <c>Industry</c> column.</summary>
    public const int IndustryMaxLength = 120;

    private LearningCourse()
    {
    }

    /// <summary>Adds a course to the platform library.</summary>
    public LearningCourse(
        string code,
        string title,
        string description,
        int lessonsCount,
        string badgeCode,
        string badgeTitle,
        string industry,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > CodeMaxLength)
        {
            throw new ArgumentException($"Course code must be 1..{CodeMaxLength} characters.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Course title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(description) || description.Length > DescriptionMaxLength)
        {
            throw new ArgumentException($"Course description must be 1..{DescriptionMaxLength} characters.", nameof(description));
        }

        if (lessonsCount is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(lessonsCount), "Course must have 1..20 lessons.");
        }

        if (string.IsNullOrWhiteSpace(badgeCode) || badgeCode.Length > BadgeCodeMaxLength
            || string.IsNullOrWhiteSpace(badgeTitle) || badgeTitle.Length > BadgeTitleMaxLength)
        {
            throw new ArgumentException("Course badge must have a code and a title within the limits.", nameof(badgeCode));
        }

        if (industry.Length > IndustryMaxLength)
        {
            throw new ArgumentException($"Industry cannot be longer than {IndustryMaxLength} characters.", nameof(industry));
        }

        Id = Guid.NewGuid();
        Code = code.Trim();
        Title = title.Trim();
        Description = description.Trim();
        LessonsCount = lessonsCount;
        BadgeCode = badgeCode.Trim();
        BadgeTitle = badgeTitle.Trim();
        Industry = industry.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Short code of the course.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Title of the course.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>What the course teaches.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Number of the lessons of the course.</summary>
    public int LessonsCount { get; private set; }

    /// <summary>Badge code issued after the course.</summary>
    public string BadgeCode { get; private set; } = string.Empty;

    /// <summary>Badge title issued after the course.</summary>
    public string BadgeTitle { get; private set; } = string.Empty;

    /// <summary>Industry of the course; empty means all industries.</summary>
    public string Industry { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>
/// Enrollment of a learner in a micro-course: the completed lessons and the badge issued after the last
/// lesson. The badge is shown in the learner profile.
/// </summary>
public sealed class CourseEnrollment
{
    /// <summary>Width of the <c>LearnerName</c> column.</summary>
    public const int LearnerNameMaxLength = 200;

    private CourseEnrollment()
    {
    }

    /// <summary>Enrolls the learner in the course.</summary>
    public CourseEnrollment(Guid courseId, string learnerName, DateTime createdAtUtc)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Enrollment must reference a course.", nameof(courseId));
        }

        if (string.IsNullOrWhiteSpace(learnerName) || learnerName.Length > LearnerNameMaxLength)
        {
            throw new ArgumentException($"Learner name must be 1..{LearnerNameMaxLength} characters.", nameof(learnerName));
        }

        Id = Guid.NewGuid();
        CourseId = courseId;
        LearnerName = learnerName.Trim();
        LessonsDone = 0;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Course of the enrollment.</summary>
    public Guid CourseId { get; private set; }

    /// <summary>Name of the learner.</summary>
    public string LearnerName { get; private set; } = string.Empty;

    /// <summary>Number of the completed lessons.</summary>
    public int LessonsDone { get; private set; }

    /// <summary>Moment the badge was issued, UTC; null until the course is complete.</summary>
    public DateTime? BadgeIssuedAtUtc { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last lesson, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>True when the badge is issued.</summary>
    public bool HasBadge => BadgeIssuedAtUtc is not null;

    /// <summary>Marks the next lesson as completed; the last lesson issues the badge.</summary>
    public void CompleteLesson(int lessonsCount, DateTime updatedAtUtc)
    {
        if (lessonsCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(lessonsCount), "Course must have at least one lesson.");
        }

        if (LessonsDone >= lessonsCount)
        {
            return;
        }

        LessonsDone++;
        UpdatedAtUtc = updatedAtUtc;
        if (LessonsDone >= lessonsCount)
        {
            BadgeIssuedAtUtc = updatedAtUtc;
        }
    }

    /// <summary>Clears the progress for a new demonstration round.</summary>
    public void Reset(DateTime updatedAtUtc)
    {
        LessonsDone = 0;
        BadgeIssuedAtUtc = null;
        UpdatedAtUtc = updatedAtUtc;
    }
}

/// <summary>Trainer task of the sandbox: a question about the synthetic dataset with the expected answer.</summary>
public sealed class SandboxTask
{
    /// <summary>Width of the <c>Code</c> column.</summary>
    public const int CodeMaxLength = 40;

    /// <summary>Width of the <c>CourseCode</c> column.</summary>
    public const int CourseCodeMaxLength = 40;

    /// <summary>Width of the <c>DatasetCode</c> column.</summary>
    public const int DatasetCodeMaxLength = 40;

    /// <summary>Width of the <c>Question</c> column.</summary>
    public const int QuestionMaxLength = 500;

    /// <summary>Width of the <c>ExpectedAnswer</c> column.</summary>
    public const int ExpectedAnswerMaxLength = 100;

    private SandboxTask()
    {
    }

    /// <summary>Adds a trainer task.</summary>
    public SandboxTask(
        string code,
        string courseCode,
        int lessonIndex,
        string datasetCode,
        string question,
        string expectedAnswer,
        int rowCount,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > CodeMaxLength)
        {
            throw new ArgumentException($"Task code must be 1..{CodeMaxLength} characters.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(courseCode) || courseCode.Length > CourseCodeMaxLength)
        {
            throw new ArgumentException($"Task course code must be 1..{CourseCodeMaxLength} characters.", nameof(courseCode));
        }

        if (lessonIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(lessonIndex), "Lesson index starts from one.");
        }

        if (string.IsNullOrWhiteSpace(datasetCode) || datasetCode.Length > DatasetCodeMaxLength)
        {
            throw new ArgumentException($"Dataset code must be 1..{DatasetCodeMaxLength} characters.", nameof(datasetCode));
        }

        if (string.IsNullOrWhiteSpace(question) || question.Length > QuestionMaxLength)
        {
            throw new ArgumentException($"Task question must be 1..{QuestionMaxLength} characters.", nameof(question));
        }

        if (string.IsNullOrWhiteSpace(expectedAnswer) || expectedAnswer.Length > ExpectedAnswerMaxLength)
        {
            throw new ArgumentException($"Expected answer must be 1..{ExpectedAnswerMaxLength} characters.", nameof(expectedAnswer));
        }

        if (rowCount is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(rowCount), "Row count must be 1..1000.");
        }

        Id = Guid.NewGuid();
        Code = code.Trim();
        CourseCode = courseCode.Trim();
        LessonIndex = lessonIndex;
        DatasetCode = datasetCode.Trim();
        Question = question.Trim();
        ExpectedAnswer = expectedAnswer.Trim();
        RowCount = rowCount;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Code of the task.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Course the task belongs to.</summary>
    public string CourseCode { get; private set; } = string.Empty;

    /// <summary>Lesson the task opens after the correct answer.</summary>
    public int LessonIndex { get; private set; }

    /// <summary>Code of the synthetic dataset of the task.</summary>
    public string DatasetCode { get; private set; } = string.Empty;

    /// <summary>Question of the task.</summary>
    public string Question { get; private set; } = string.Empty;

    /// <summary>Expected answer of the task.</summary>
    public string ExpectedAnswer { get; private set; } = string.Empty;

    /// <summary>Number of the dataset rows the answer is based on.</summary>
    public int RowCount { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Attempt of the learner in the sandbox task.</summary>
public sealed class SandboxAttempt
{
    /// <summary>Width of the <c>LearnerName</c> column.</summary>
    public const int LearnerNameMaxLength = 200;

    /// <summary>Width of the <c>Answer</c> column.</summary>
    public const int AnswerMaxLength = 200;

    private SandboxAttempt()
    {
    }

    /// <summary>Records the attempt of the learner.</summary>
    public SandboxAttempt(Guid taskId, string learnerName, string answer, bool isCorrect, DateTime createdAtUtc)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException("Attempt must reference a task.", nameof(taskId));
        }

        if (string.IsNullOrWhiteSpace(learnerName) || learnerName.Length > LearnerNameMaxLength)
        {
            throw new ArgumentException($"Learner name must be 1..{LearnerNameMaxLength} characters.", nameof(learnerName));
        }

        if (answer.Length > AnswerMaxLength)
        {
            throw new ArgumentException($"Answer cannot be longer than {AnswerMaxLength} characters.", nameof(answer));
        }

        Id = Guid.NewGuid();
        TaskId = taskId;
        LearnerName = learnerName.Trim();
        Answer = answer.Trim();
        IsCorrect = isCorrect;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Task of the attempt.</summary>
    public Guid TaskId { get; private set; }

    /// <summary>Name of the learner.</summary>
    public string LearnerName { get; private set; } = string.Empty;

    /// <summary>Answer of the learner.</summary>
    public string Answer { get; private set; } = string.Empty;

    /// <summary>True when the answer was correct.</summary>
    public bool IsCorrect { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
