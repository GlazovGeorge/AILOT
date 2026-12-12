using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="AttributionVisit"/>.</summary>
public sealed class AttributionVisitConfiguration : IEntityTypeConfiguration<AttributionVisit>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AttributionVisit> builder)
    {
        builder.ToTable("AttributionVisits");
        builder.HasKey(visit => visit.Id);
        builder.Property(visit => visit.Source).HasMaxLength(AttributionVisit.SourceMaxLength).IsRequired();
        builder.Property(visit => visit.Medium).HasMaxLength(AttributionVisit.MediumMaxLength).IsRequired();
        builder.Property(visit => visit.Campaign).HasMaxLength(AttributionVisit.CampaignMaxLength).IsRequired();
        builder.Property(visit => visit.Landing).HasMaxLength(AttributionVisit.LandingMaxLength).IsRequired();
        builder.Property(visit => visit.CreatedAtUtc).IsRequired();
        builder.HasIndex(visit => visit.Source);
    }
}

/// <summary>EF mapping of <see cref="AttributionDeal"/>.</summary>
public sealed class AttributionDealConfiguration : IEntityTypeConfiguration<AttributionDeal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AttributionDeal> builder)
    {
        builder.ToTable("AttributionDeals");
        builder.HasKey(deal => deal.Id);
        builder.Property(deal => deal.AmountKopecks).IsRequired();
        builder.Property(deal => deal.CreatedAtUtc).IsRequired();
        builder.HasIndex(deal => deal.VisitId);
    }
}
