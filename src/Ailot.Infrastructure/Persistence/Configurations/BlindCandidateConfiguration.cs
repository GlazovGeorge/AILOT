using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="BlindCandidate"/>.</summary>
public sealed class BlindCandidateConfiguration : IEntityTypeConfiguration<BlindCandidate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BlindCandidate> builder)
    {
        builder.ToTable("BlindCandidates");
        builder.HasKey(candidate => candidate.Id);
        builder.Property(candidate => candidate.SellerName).HasMaxLength(BlindCandidate.SellerNameMaxLength).IsRequired();
        builder.Property(candidate => candidate.Stack).HasMaxLength(BlindCandidate.StackMaxLength).IsRequired();
        builder.Property(candidate => candidate.Industries).HasMaxLength(BlindCandidate.IndustriesMaxLength).IsRequired();
        builder.Property(candidate => candidate.ConfirmedCases).IsRequired();
        builder.Property(candidate => candidate.CreatedAtUtc).IsRequired();
        builder.HasIndex(candidate => candidate.Order).IsUnique();
    }
}
