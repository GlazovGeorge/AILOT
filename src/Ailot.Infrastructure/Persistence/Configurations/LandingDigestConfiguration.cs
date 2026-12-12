using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="AbExperiment"/>.</summary>
public sealed class AbExperimentConfiguration : IEntityTypeConfiguration<AbExperiment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AbExperiment> builder)
    {
        builder.ToTable("AbExperiments");
        builder.HasKey(experiment => experiment.Id);
        builder.Property(experiment => experiment.Name).HasMaxLength(AbExperiment.NameMaxLength).IsRequired();
        builder.Property(experiment => experiment.VariantA).HasMaxLength(AbExperiment.VariantMaxLength).IsRequired();
        builder.Property(experiment => experiment.VariantB).HasMaxLength(AbExperiment.VariantMaxLength).IsRequired();
        builder.Property(experiment => experiment.Kind).IsRequired();
        builder.Property(experiment => experiment.CreatedAtUtc).IsRequired();
    }
}

/// <summary>EF mapping of <see cref="AbEvent"/>.</summary>
public sealed class AbEventConfiguration : IEntityTypeConfiguration<AbEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AbEvent> builder)
    {
        builder.ToTable("AbEvents");
        builder.HasKey(abEvent => abEvent.Id);
        builder.Property(abEvent => abEvent.Variant).HasMaxLength(1).IsRequired();
        builder.Property(abEvent => abEvent.Kind).IsRequired();
        builder.Property(abEvent => abEvent.CreatedAtUtc).IsRequired();
        builder.HasIndex(abEvent => abEvent.ExperimentId);
    }
}

/// <summary>EF mapping of <see cref="DigestSubscriber"/>.</summary>
public sealed class DigestSubscriberConfiguration : IEntityTypeConfiguration<DigestSubscriber>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DigestSubscriber> builder)
    {
        builder.ToTable("DigestSubscribers");
        builder.HasKey(subscriber => subscriber.Id);
        builder.Property(subscriber => subscriber.Email).HasMaxLength(DigestSubscriber.EmailMaxLength).IsRequired();
        builder.Property(subscriber => subscriber.Industry).HasMaxLength(DigestSubscriber.IndustryMaxLength).IsRequired();
        builder.Property(subscriber => subscriber.IsActive).IsRequired();
        builder.Property(subscriber => subscriber.CreatedAtUtc).IsRequired();
        builder.HasIndex(subscriber => new { subscriber.Email, subscriber.Industry }).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="DigestIssue"/>.</summary>
public sealed class DigestIssueConfiguration : IEntityTypeConfiguration<DigestIssue>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DigestIssue> builder)
    {
        builder.ToTable("DigestIssues");
        builder.HasKey(issue => issue.Id);
        builder.Property(issue => issue.Title).HasMaxLength(DigestIssue.TitleMaxLength).IsRequired();
        builder.Property(issue => issue.Industry).HasMaxLength(DigestIssue.IndustryMaxLength).IsRequired();
        builder.Property(issue => issue.Content).HasMaxLength(DigestIssue.ContentMaxLength).IsRequired();
        builder.Property(issue => issue.Recipients).IsRequired();
        builder.Property(issue => issue.CreatedAtUtc).IsRequired();
    }
}
