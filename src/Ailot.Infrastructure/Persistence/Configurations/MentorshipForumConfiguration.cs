using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="Mentor"/>.</summary>
public sealed class MentorConfiguration : IEntityTypeConfiguration<Mentor>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Mentor> builder)
    {
        builder.ToTable("Mentors");
        builder.HasKey(mentor => mentor.Id);
        builder.Property(mentor => mentor.Name).HasMaxLength(Mentor.NameMaxLength).IsRequired();
        builder.Property(mentor => mentor.Title).HasMaxLength(Mentor.TitleMaxLength).IsRequired();
        builder.Property(mentor => mentor.Bio).HasMaxLength(Mentor.BioMaxLength).IsRequired();
        builder.Property(mentor => mentor.Industries).HasMaxLength(Mentor.IndustriesMaxLength).IsRequired();
        builder.Property(mentor => mentor.RatePerHourKopecks).IsRequired();
        builder.Property(mentor => mentor.Verified).IsRequired();
        builder.Property(mentor => mentor.CreatedAtUtc).IsRequired();
    }
}

/// <summary>EF mapping of <see cref="MentorBooking"/>.</summary>
public sealed class MentorBookingConfiguration : IEntityTypeConfiguration<MentorBooking>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MentorBooking> builder)
    {
        builder.ToTable("MentorBookings");
        builder.HasKey(booking => booking.Id);
        builder.Property(booking => booking.JuniorName).HasMaxLength(MentorBooking.JuniorNameMaxLength).IsRequired();
        builder.Property(booking => booking.StartsAtUtc).IsRequired();
        builder.Property(booking => booking.PriceKopecks).IsRequired();
        builder.Property(booking => booking.Status).IsRequired();
        builder.Property(booking => booking.CreatedAtUtc).IsRequired();
        builder.Property(booking => booking.UpdatedAtUtc).IsRequired();
        builder.HasIndex(booking => booking.MentorId);
    }
}

/// <summary>EF mapping of <see cref="ForumQuestion"/>.</summary>
public sealed class ForumQuestionConfiguration : IEntityTypeConfiguration<ForumQuestion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ForumQuestion> builder)
    {
        builder.ToTable("ForumQuestions");
        builder.HasKey(question => question.Id);
        builder.Property(question => question.Title).HasMaxLength(ForumQuestion.TitleMaxLength).IsRequired();
        builder.Property(question => question.Body).HasMaxLength(ForumQuestion.BodyMaxLength).IsRequired();
        builder.Property(question => question.Industry).HasMaxLength(ForumQuestion.IndustryMaxLength).IsRequired();
        builder.Property(question => question.Author).HasMaxLength(ForumQuestion.AuthorMaxLength).IsRequired();
        builder.Property(question => question.Status).IsRequired();
        builder.Property(question => question.CreatedAtUtc).IsRequired();
        builder.Property(question => question.UpdatedAtUtc).IsRequired();
        builder.HasIndex(question => question.Industry);
        builder.HasIndex(question => question.Status);
    }
}

/// <summary>EF mapping of <see cref="ForumAnswer"/>.</summary>
public sealed class ForumAnswerConfiguration : IEntityTypeConfiguration<ForumAnswer>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ForumAnswer> builder)
    {
        builder.ToTable("ForumAnswers");
        builder.HasKey(answer => answer.Id);
        builder.Property(answer => answer.Author).HasMaxLength(ForumAnswer.AuthorMaxLength).IsRequired();
        builder.Property(answer => answer.Body).HasMaxLength(ForumAnswer.BodyMaxLength).IsRequired();
        builder.Property(answer => answer.UsefulVotes).IsRequired();
        builder.Property(answer => answer.CreatedAtUtc).IsRequired();
        builder.HasIndex(answer => answer.QuestionId);
    }
}
