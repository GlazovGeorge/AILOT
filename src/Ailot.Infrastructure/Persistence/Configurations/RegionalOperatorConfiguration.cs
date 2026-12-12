using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="RegionalOperator"/>.</summary>
public sealed class RegionalOperatorConfiguration : IEntityTypeConfiguration<RegionalOperator>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RegionalOperator> builder)
    {
        builder.ToTable("RegionalOperators");
        builder.HasKey(operatorItem => operatorItem.Id);
        builder.Property(operatorItem => operatorItem.Name).HasMaxLength(RegionalOperator.NameMaxLength).IsRequired();
        builder.Property(operatorItem => operatorItem.Region).HasMaxLength(RegionalOperator.RegionMaxLength).IsRequired();
        builder.Property(operatorItem => operatorItem.Permissions).HasMaxLength(RegionalOperator.PermissionsMaxLength).IsRequired();
        builder.Property(operatorItem => operatorItem.CreatedAtUtc).IsRequired();
    }
}

/// <summary>EF mapping of <see cref="OperatorDeal"/>.</summary>
public sealed class OperatorDealConfiguration : IEntityTypeConfiguration<OperatorDeal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OperatorDeal> builder)
    {
        builder.ToTable("OperatorDeals");
        builder.HasKey(deal => deal.Id);
        builder.Property(deal => deal.Title).HasMaxLength(OperatorDeal.TitleMaxLength).IsRequired();
        builder.Property(deal => deal.CustomerName).HasMaxLength(OperatorDeal.CustomerNameMaxLength).IsRequired();
        builder.Property(deal => deal.AmountKopecks).IsRequired();
        builder.Property(deal => deal.Stage).HasMaxLength(OperatorDeal.StageMaxLength).IsRequired();
        builder.Property(deal => deal.CreatedAtUtc).IsRequired();
        builder.HasIndex(deal => deal.OperatorId);
    }
}
