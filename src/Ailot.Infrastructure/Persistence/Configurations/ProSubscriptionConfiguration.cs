using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ProSubscription"/>.</summary>
public sealed class ProSubscriptionConfiguration : IEntityTypeConfiguration<ProSubscription>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProSubscription> builder)
    {
        builder.ToTable("ProSubscriptions");
        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.SellerName).HasMaxLength(ProSubscription.SellerNameMaxLength).IsRequired();
        builder.Property(subscription => subscription.Plan).IsRequired();
        builder.Property(subscription => subscription.MonthlyPriceKopecks).IsRequired();
        builder.Property(subscription => subscription.MaxSolutions).IsRequired();
        builder.Property(subscription => subscription.MaxResponses).IsRequired();
        builder.Property(subscription => subscription.ResponsesUsed).IsRequired();
        builder.Property(subscription => subscription.SinceUtc).IsRequired();
        builder.Property(subscription => subscription.UpdatedAtUtc).IsRequired();
        builder.HasIndex(subscription => subscription.SellerName).IsUnique();
    }
}
