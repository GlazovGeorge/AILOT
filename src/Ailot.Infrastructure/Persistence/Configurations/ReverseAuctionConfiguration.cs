using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ReverseAuction"/>.</summary>
public sealed class ReverseAuctionConfiguration : IEntityTypeConfiguration<ReverseAuction>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ReverseAuction> builder)
    {
        builder.ToTable("ReverseAuctions");
        builder.HasKey(auction => auction.Id);
        builder.Property(auction => auction.Title).HasMaxLength(ReverseAuction.TitleMaxLength).IsRequired();
        builder.Property(auction => auction.Kpi).HasMaxLength(ReverseAuction.KpiMaxLength).IsRequired();
        builder.Property(auction => auction.CustomerName).HasMaxLength(ReverseAuction.CustomerNameMaxLength).IsRequired();
        builder.Property(auction => auction.Status).IsRequired();
        builder.Property(auction => auction.CreatedAtUtc).IsRequired();
        builder.Property(auction => auction.UpdatedAtUtc).IsRequired();
        builder.HasMany(auction => auction.Bids)
            .WithOne()
            .HasForeignKey(bid => bid.AuctionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(auction => auction.Status);
    }
}

/// <summary>EF mapping of <see cref="AuctionBid"/>.</summary>
public sealed class AuctionBidConfiguration : IEntityTypeConfiguration<AuctionBid>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AuctionBid> builder)
    {
        builder.ToTable("AuctionBids");
        builder.HasKey(bid => bid.Id);
        builder.Property(bid => bid.ExecutorName).HasMaxLength(AuctionBid.ExecutorNameMaxLength).IsRequired();
        builder.Property(bid => bid.PriceKopecks).IsRequired();
        builder.Property(bid => bid.Days).IsRequired();
        builder.Property(bid => bid.Comment).HasMaxLength(AuctionBid.CommentMaxLength).IsRequired();
        builder.Property(bid => bid.CreatedAtUtc).IsRequired();
        builder.HasIndex(bid => bid.AuctionId);
    }
}
