using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="Arbitrator"/>.</summary>
public sealed class ArbitratorConfiguration : IEntityTypeConfiguration<Arbitrator>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Arbitrator> builder)
    {
        builder.ToTable("Arbitrators");
        builder.HasKey(arbitrator => arbitrator.Id);
        builder.Property(arbitrator => arbitrator.Name).HasMaxLength(Arbitrator.NameMaxLength).IsRequired();
        builder.Property(arbitrator => arbitrator.Specialization).HasMaxLength(Arbitrator.SpecializationMaxLength).IsRequired();
        builder.Property(arbitrator => arbitrator.Status).IsRequired();
        builder.Property(arbitrator => arbitrator.CasesHandled).IsRequired();
        builder.Property(arbitrator => arbitrator.DecisionsForCustomer).IsRequired();
        builder.Property(arbitrator => arbitrator.DecisionsForExecutor).IsRequired();
        builder.Property(arbitrator => arbitrator.CreatedAtUtc).IsRequired();
    }
}

/// <summary>EF mapping of <see cref="DisputeArbitration"/>.</summary>
public sealed class DisputeArbitrationConfiguration : IEntityTypeConfiguration<DisputeArbitration>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DisputeArbitration> builder)
    {
        builder.ToTable("DisputeArbitrations");
        builder.HasKey(dispute => dispute.Id);
        builder.Property(dispute => dispute.Status).IsRequired();
        builder.Property(dispute => dispute.Comment).HasMaxLength(DisputeArbitration.CommentMaxLength);
        builder.Property(dispute => dispute.AssignedAtUtc).IsRequired();
        builder.Property(dispute => dispute.UpdatedAtUtc).IsRequired();
        builder.HasIndex(dispute => dispute.EscrowId).IsUnique();
        builder.HasIndex(dispute => dispute.ArbitratorId);
    }
}
