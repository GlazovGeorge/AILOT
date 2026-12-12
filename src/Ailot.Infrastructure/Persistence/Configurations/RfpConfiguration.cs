using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="RfpRequest"/>.</summary>
public sealed class RfpRequestConfiguration : IEntityTypeConfiguration<RfpRequest>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RfpRequest> builder)
    {
        builder.ToTable("RfpRequests");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Title).HasMaxLength(RfpRequest.TitleMaxLength).IsRequired();
        builder.Property(request => request.Kpi).HasMaxLength(RfpRequest.KpiMaxLength).IsRequired();
        builder.Property(request => request.CustomerName).HasMaxLength(RfpRequest.CustomerNameMaxLength).IsRequired();
        builder.Property(request => request.Status).IsRequired();
        builder.Property(request => request.CreatedAtUtc).IsRequired();
        builder.Property(request => request.UpdatedAtUtc).IsRequired();
        builder.HasMany(request => request.Invites)
            .WithOne()
            .HasForeignKey(invite => invite.RequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(request => request.Proposals)
            .WithOne()
            .HasForeignKey(proposal => proposal.RequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(request => request.Status);
    }
}

/// <summary>EF mapping of <see cref="RfpInvite"/>.</summary>
public sealed class RfpInviteConfiguration : IEntityTypeConfiguration<RfpInvite>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RfpInvite> builder)
    {
        builder.ToTable("RfpInvites");
        builder.HasKey(invite => invite.Id);
        builder.Property(invite => invite.ExecutorName).HasMaxLength(RfpInvite.ExecutorNameMaxLength).IsRequired();
        builder.Property(invite => invite.InvitedAtUtc).IsRequired();
        builder.HasIndex(invite => new { invite.RequestId, invite.ExecutorName }).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="RfpProposal"/>.</summary>
public sealed class RfpProposalConfiguration : IEntityTypeConfiguration<RfpProposal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RfpProposal> builder)
    {
        builder.ToTable("RfpProposals");
        builder.HasKey(proposal => proposal.Id);
        builder.Property(proposal => proposal.ExecutorName).HasMaxLength(RfpProposal.ExecutorNameMaxLength).IsRequired();
        builder.Property(proposal => proposal.PriceKopecks).IsRequired();
        builder.Property(proposal => proposal.Days).IsRequired();
        builder.Property(proposal => proposal.Comment).HasMaxLength(RfpProposal.CommentMaxLength).IsRequired();
        builder.Property(proposal => proposal.CreatedAtUtc).IsRequired();
        builder.HasIndex(proposal => new { proposal.RequestId, proposal.ExecutorName }).IsUnique();
    }
}
