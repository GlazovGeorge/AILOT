using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="VideoMeeting"/>.</summary>
public sealed class VideoMeetingConfiguration : IEntityTypeConfiguration<VideoMeeting>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<VideoMeeting> builder)
    {
        builder.ToTable("VideoMeetings");
        builder.HasKey(meeting => meeting.Id);
        builder.Property(meeting => meeting.Title).HasMaxLength(VideoMeeting.TitleMaxLength).IsRequired();
        builder.Property(meeting => meeting.DealName).HasMaxLength(VideoMeeting.DealNameMaxLength).IsRequired();
        builder.Property(meeting => meeting.Participants).HasMaxLength(VideoMeeting.ParticipantsMaxLength).IsRequired();
        builder.Property(meeting => meeting.JoinUrl).HasMaxLength(VideoMeeting.UrlMaxLength).IsRequired();
        builder.Property(meeting => meeting.RecordingUrl).HasMaxLength(VideoMeeting.UrlMaxLength);
        builder.Property(meeting => meeting.Status).IsRequired();
        builder.Property(meeting => meeting.StartsAtUtc).IsRequired();
        builder.Property(meeting => meeting.CreatedAtUtc).IsRequired();
        builder.Property(meeting => meeting.UpdatedAtUtc).IsRequired();
        builder.HasIndex(meeting => meeting.StartsAtUtc);
    }
}

/// <summary>EF mapping of <see cref="BotSubscriber"/>.</summary>
public sealed class BotSubscriberConfiguration : IEntityTypeConfiguration<BotSubscriber>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BotSubscriber> builder)
    {
        builder.ToTable("BotSubscribers");
        builder.HasKey(subscriber => subscriber.Id);
        builder.Property(subscriber => subscriber.Name).HasMaxLength(BotSubscriber.NameMaxLength).IsRequired();
        builder.Property(subscriber => subscriber.ChatId).HasMaxLength(BotSubscriber.ChatIdMaxLength).IsRequired();
        builder.Property(subscriber => subscriber.CreatedAtUtc).IsRequired();
        builder.HasIndex(subscriber => subscriber.ChatId).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="BotMessage"/>.</summary>
public sealed class BotMessageConfiguration : IEntityTypeConfiguration<BotMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BotMessage> builder)
    {
        builder.ToTable("BotMessages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Direction).IsRequired();
        builder.Property(message => message.Text).HasMaxLength(BotMessage.TextMaxLength).IsRequired();
        builder.Property(message => message.CreatedAtUtc).IsRequired();
        builder.HasIndex(message => message.SubscriberId);
    }
}
