using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="LearningCourse"/>.</summary>
public sealed class LearningCourseConfiguration : IEntityTypeConfiguration<LearningCourse>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LearningCourse> builder)
    {
        builder.ToTable("LearningCourses");
        builder.HasKey(course => course.Id);
        builder.Property(course => course.Code).HasMaxLength(LearningCourse.CodeMaxLength).IsRequired();
        builder.Property(course => course.Title).HasMaxLength(LearningCourse.TitleMaxLength).IsRequired();
        builder.Property(course => course.Description).HasMaxLength(LearningCourse.DescriptionMaxLength).IsRequired();
        builder.Property(course => course.BadgeCode).HasMaxLength(LearningCourse.BadgeCodeMaxLength).IsRequired();
        builder.Property(course => course.BadgeTitle).HasMaxLength(LearningCourse.BadgeTitleMaxLength).IsRequired();
        builder.Property(course => course.Industry).HasMaxLength(LearningCourse.IndustryMaxLength).IsRequired();
        builder.Property(course => course.CreatedAtUtc).IsRequired();
        builder.HasIndex(course => course.Code).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="CourseEnrollment"/>.</summary>
public sealed class CourseEnrollmentConfiguration : IEntityTypeConfiguration<CourseEnrollment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CourseEnrollment> builder)
    {
        builder.ToTable("CourseEnrollments");
        builder.HasKey(enrollment => enrollment.Id);
        builder.Property(enrollment => enrollment.LearnerName).HasMaxLength(CourseEnrollment.LearnerNameMaxLength).IsRequired();
        builder.Property(enrollment => enrollment.LessonsDone).IsRequired();
        builder.Property(enrollment => enrollment.CreatedAtUtc).IsRequired();
        builder.Property(enrollment => enrollment.UpdatedAtUtc).IsRequired();
        builder.HasIndex(enrollment => new { enrollment.CourseId, enrollment.LearnerName }).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="SandboxTask"/>.</summary>
public sealed class SandboxTaskConfiguration : IEntityTypeConfiguration<SandboxTask>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SandboxTask> builder)
    {
        builder.ToTable("SandboxTasks");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Code).HasMaxLength(SandboxTask.CodeMaxLength).IsRequired();
        builder.Property(task => task.CourseCode).HasMaxLength(SandboxTask.CourseCodeMaxLength).IsRequired();
        builder.Property(task => task.DatasetCode).HasMaxLength(SandboxTask.DatasetCodeMaxLength).IsRequired();
        builder.Property(task => task.Question).HasMaxLength(SandboxTask.QuestionMaxLength).IsRequired();
        builder.Property(task => task.ExpectedAnswer).HasMaxLength(SandboxTask.ExpectedAnswerMaxLength).IsRequired();
        builder.Property(task => task.LessonIndex).IsRequired();
        builder.Property(task => task.RowCount).IsRequired();
        builder.Property(task => task.CreatedAtUtc).IsRequired();
        builder.HasIndex(task => task.Code).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="SandboxAttempt"/>.</summary>
public sealed class SandboxAttemptConfiguration : IEntityTypeConfiguration<SandboxAttempt>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SandboxAttempt> builder)
    {
        builder.ToTable("SandboxAttempts");
        builder.HasKey(attempt => attempt.Id);
        builder.Property(attempt => attempt.LearnerName).HasMaxLength(SandboxAttempt.LearnerNameMaxLength).IsRequired();
        builder.Property(attempt => attempt.Answer).HasMaxLength(SandboxAttempt.AnswerMaxLength).IsRequired();
        builder.Property(attempt => attempt.IsCorrect).IsRequired();
        builder.Property(attempt => attempt.CreatedAtUtc).IsRequired();
        builder.HasIndex(attempt => attempt.TaskId);
    }
}
