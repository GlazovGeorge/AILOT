using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="GuideItem"/>.</summary>
public sealed class GuideItemConfiguration : IEntityTypeConfiguration<GuideItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuideItem> builder)
    {
        builder.ToTable("Guides");
        builder.HasKey(guide => guide.Id);
        builder.Property(guide => guide.Code).HasMaxLength(GuideItem.CodeMaxLength).IsRequired();
        builder.Property(guide => guide.Title).HasMaxLength(GuideItem.TitleMaxLength).IsRequired();
        builder.Property(guide => guide.Category).HasMaxLength(GuideItem.CategoryMaxLength).IsRequired();
        builder.Property(guide => guide.Summary).HasMaxLength(GuideItem.SummaryMaxLength).IsRequired();
        builder.Property(guide => guide.Body).HasMaxLength(GuideItem.BodyMaxLength).IsRequired();
        builder.Property(guide => guide.Tags).HasMaxLength(GuideItem.TagsMaxLength).IsRequired();
        builder.Property(guide => guide.CreatedAtUtc).IsRequired();
        builder.HasIndex(guide => guide.Code).IsUnique();
        builder.HasIndex(guide => guide.Category);
    }
}

/// <summary>EF mapping of <see cref="Webinar"/>.</summary>
public sealed class WebinarConfiguration : IEntityTypeConfiguration<Webinar>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Webinar> builder)
    {
        builder.ToTable("Webinars");
        builder.HasKey(webinar => webinar.Id);
        builder.Property(webinar => webinar.Title).HasMaxLength(Webinar.TitleMaxLength).IsRequired();
        builder.Property(webinar => webinar.Speaker).HasMaxLength(Webinar.SpeakerMaxLength).IsRequired();
        builder.Property(webinar => webinar.Format).HasMaxLength(Webinar.FormatMaxLength).IsRequired();
        builder.Property(webinar => webinar.JoinUrl).HasMaxLength(Webinar.JoinUrlMaxLength).IsRequired();
        builder.Property(webinar => webinar.Description).HasMaxLength(Webinar.DescriptionMaxLength).IsRequired();
        builder.Property(webinar => webinar.StartsAtUtc).IsRequired();
        builder.HasIndex(webinar => webinar.StartsAtUtc);
    }
}

/// <summary>EF mapping of <see cref="WebinarRegistration"/>.</summary>
public sealed class WebinarRegistrationConfiguration : IEntityTypeConfiguration<WebinarRegistration>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WebinarRegistration> builder)
    {
        builder.ToTable("WebinarRegistrations");
        builder.HasKey(registration => registration.Id);
        builder.Property(registration => registration.Name).HasMaxLength(WebinarRegistration.NameMaxLength).IsRequired();
        builder.Property(registration => registration.Email).HasMaxLength(WebinarRegistration.EmailMaxLength).IsRequired();
        builder.Property(registration => registration.Question).HasMaxLength(Webinar.QuestionMaxLength).IsRequired();
        builder.Property(registration => registration.CreatedAtUtc).IsRequired();
        builder.HasIndex(registration => new { registration.WebinarId, registration.Email }).IsUnique();
    }
}
