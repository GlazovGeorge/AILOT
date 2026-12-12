using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ApiClient"/>.</summary>
public sealed class ApiClientConfiguration : IEntityTypeConfiguration<ApiClient>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ApiClient> builder)
    {
        builder.ToTable("ApiClients");
        builder.HasKey(client => client.Id);
        builder.Property(client => client.Name).HasMaxLength(ApiClient.NameMaxLength).IsRequired();
        builder.Property(client => client.Company).HasMaxLength(ApiClient.CompanyMaxLength).IsRequired();
        builder.Property(client => client.ApiKey).HasMaxLength(ApiClient.ApiKeyMaxLength).IsRequired();
        builder.Property(client => client.IsActive).IsRequired();
        builder.Property(client => client.CreatedAtUtc).IsRequired();
        builder.HasIndex(client => client.ApiKey).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="WebhookSubscription"/>.</summary>
public sealed class WebhookSubscriptionConfiguration : IEntityTypeConfiguration<WebhookSubscription>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WebhookSubscription> builder)
    {
        builder.ToTable("WebhookSubscriptions");
        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.Url).HasMaxLength(WebhookSubscription.UrlMaxLength).IsRequired();
        builder.Property(subscription => subscription.Events).HasMaxLength(WebhookSubscription.EventsMaxLength).IsRequired();
        builder.Property(subscription => subscription.IsActive).IsRequired();
        builder.Property(subscription => subscription.CreatedAtUtc).IsRequired();
        builder.HasIndex(subscription => subscription.ClientId);
    }
}

/// <summary>EF mapping of <see cref="WebhookDelivery"/>.</summary>
public sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WebhookDelivery> builder)
    {
        builder.ToTable("WebhookDeliveries");
        builder.HasKey(delivery => delivery.Id);
        builder.Property(delivery => delivery.EventName).HasMaxLength(WebhookDelivery.EventMaxLength).IsRequired();
        builder.Property(delivery => delivery.Payload).HasMaxLength(WebhookDelivery.PayloadMaxLength).IsRequired();
        builder.Property(delivery => delivery.Status).HasMaxLength(WebhookDelivery.StatusMaxLength).IsRequired();
        builder.Property(delivery => delivery.CreatedAtUtc).IsRequired();
        builder.HasIndex(delivery => delivery.SubscriptionId);
    }
}

/// <summary>EF mapping of <see cref="CrmConnection"/>.</summary>
public sealed class CrmConnectionConfiguration : IEntityTypeConfiguration<CrmConnection>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CrmConnection> builder)
    {
        builder.ToTable("CrmConnections");
        builder.HasKey(connection => connection.Id);
        builder.Property(connection => connection.DisplayName).HasMaxLength(CrmConnection.DisplayNameMaxLength).IsRequired();
        builder.Property(connection => connection.Provider).IsRequired();
        builder.Property(connection => connection.Status).IsRequired();
        builder.Property(connection => connection.CreatedAtUtc).IsRequired();
        builder.Property(connection => connection.UpdatedAtUtc).IsRequired();
    }
}

/// <summary>EF mapping of <see cref="CrmSyncLog"/>.</summary>
public sealed class CrmSyncLogConfiguration : IEntityTypeConfiguration<CrmSyncLog>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CrmSyncLog> builder)
    {
        builder.ToTable("CrmSyncLogs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Summary).HasMaxLength(CrmSyncLog.SummaryMaxLength).IsRequired();
        builder.Property(log => log.Items).IsRequired();
        builder.Property(log => log.CreatedAtUtc).IsRequired();
        builder.HasIndex(log => log.ConnectionId);
    }
}
