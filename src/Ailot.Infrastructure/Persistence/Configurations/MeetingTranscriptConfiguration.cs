using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="MeetingTranscript"/>.</summary>
public sealed class MeetingTranscriptConfiguration : IEntityTypeConfiguration<MeetingTranscript>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MeetingTranscript> builder)
    {
        builder.ToTable("MeetingTranscripts");
        builder.HasKey(transcript => transcript.Id);
        builder.Property(transcript => transcript.Title).HasMaxLength(MeetingTranscript.TitleMaxLength).IsRequired();
        builder.Property(transcript => transcript.Transcript).HasMaxLength(MeetingTranscript.TranscriptMaxLength).IsRequired();
        builder.Property(transcript => transcript.Summary).HasMaxLength(MeetingTranscript.SummaryMaxLength).IsRequired();
        builder.Property(transcript => transcript.CreatedAtUtc).IsRequired();
        builder.HasIndex(transcript => transcript.CreatedAtUtc);
    }
}
