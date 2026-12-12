using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="PwaPushSubscription"/>.</summary>
public sealed class PwaPushSubscriptionConfiguration : IEntityTypeConfiguration<PwaPushSubscription>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PwaPushSubscription> builder)
    {
        builder.ToTable("PwaPushSubscriptions");
        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.Endpoint).HasMaxLength(PwaPushSubscription.EndpointMaxLength).IsRequired();
        builder.Property(subscription => subscription.Topics).HasMaxLength(PwaPushSubscription.TopicsMaxLength).IsRequired();
        builder.Property(subscription => subscription.IsActive).IsRequired();
        builder.Property(subscription => subscription.CreatedAtUtc).IsRequired();
        builder.HasIndex(subscription => subscription.Endpoint).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="PwaPushMessage"/>.</summary>
public sealed class PwaPushMessageConfiguration : IEntityTypeConfiguration<PwaPushMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PwaPushMessage> builder)
    {
        builder.ToTable("PwaPushMessages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Title).HasMaxLength(PwaPushMessage.TitleMaxLength).IsRequired();
        builder.Property(message => message.Body).HasMaxLength(PwaPushMessage.BodyMaxLength).IsRequired();
        builder.Property(message => message.CreatedAtUtc).IsRequired();
        builder.HasIndex(message => message.SubscriptionId);
    }
}
