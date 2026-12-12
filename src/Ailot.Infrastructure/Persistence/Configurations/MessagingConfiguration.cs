using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ChatThread"/>.</summary>
public sealed class ChatThreadConfiguration : IEntityTypeConfiguration<ChatThread>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ChatThread> builder)
    {
        builder.ToTable("ChatThreads");
        builder.HasKey(thread => thread.Id);
        builder.Property(thread => thread.DealName).HasMaxLength(ChatThread.DealNameMaxLength).IsRequired();
        builder.Property(thread => thread.CustomerName).HasMaxLength(ChatThread.PartyMaxLength).IsRequired();
        builder.Property(thread => thread.ExecutorName).HasMaxLength(ChatThread.PartyMaxLength).IsRequired();
        builder.Property(thread => thread.CreatedAtUtc).IsRequired();
        builder.Property(thread => thread.UpdatedAtUtc).IsRequired();
        builder.HasIndex(thread => thread.UpdatedAtUtc);
    }
}

/// <summary>EF mapping of <see cref="ChatMessage"/>.</summary>
public sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Author).HasMaxLength(ChatMessage.AuthorMaxLength).IsRequired();
        builder.Property(message => message.Text).HasMaxLength(ChatMessage.TextMaxLength).IsRequired();
        builder.Property(message => message.AttachmentName).HasMaxLength(ChatMessage.AttachmentMaxLength);
        builder.Property(message => message.CreatedAtUtc).IsRequired();
        builder.HasIndex(message => message.ThreadId);
    }
}

/// <summary>EF mapping of <see cref="InboxItem"/>.</summary>
public sealed class InboxItemConfiguration : IEntityTypeConfiguration<InboxItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InboxItem> builder)
    {
        builder.ToTable("InboxItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Contact).HasMaxLength(InboxItem.ContactMaxLength).IsRequired();
        builder.Property(item => item.Subject).HasMaxLength(InboxItem.SubjectMaxLength).IsRequired();
        builder.Property(item => item.Body).HasMaxLength(InboxItem.BodyMaxLength).IsRequired();
        builder.Property(item => item.Channel).IsRequired();
        builder.Property(item => item.Status).IsRequired();
        builder.Property(item => item.AssignedTo).HasMaxLength(InboxItem.AssignedToMaxLength);
        builder.Property(item => item.CreatedAtUtc).IsRequired();
        builder.Property(item => item.UpdatedAtUtc).IsRequired();
        builder.HasIndex(item => item.Status);
        builder.HasIndex(item => item.Channel);
    }
}

/// <summary>EF mapping of <see cref="InboxReply"/>.</summary>
public sealed class InboxReplyConfiguration : IEntityTypeConfiguration<InboxReply>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InboxReply> builder)
    {
        builder.ToTable("InboxReplies");
        builder.HasKey(reply => reply.Id);
        builder.Property(reply => reply.Author).HasMaxLength(InboxReply.AuthorMaxLength).IsRequired();
        builder.Property(reply => reply.Text).HasMaxLength(InboxReply.TextMaxLength).IsRequired();
        builder.Property(reply => reply.CreatedAtUtc).IsRequired();
        builder.HasIndex(reply => reply.ItemId);
    }
}
