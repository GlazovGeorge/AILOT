using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="ComplianceRequirement"/>.</summary>
public sealed class ComplianceRequirementConfiguration : IEntityTypeConfiguration<ComplianceRequirement>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ComplianceRequirement> builder)
    {
        builder.ToTable("ComplianceRequirements");
        builder.HasKey(requirement => requirement.Id);
        builder.Property(requirement => requirement.Code).HasMaxLength(ComplianceRequirement.CodeMaxLength).IsRequired();
        builder.Property(requirement => requirement.Title).HasMaxLength(ComplianceRequirement.TitleMaxLength).IsRequired();
        builder.Property(requirement => requirement.Regulator).HasMaxLength(ComplianceRequirement.RegulatorMaxLength).IsRequired();
        builder.Property(requirement => requirement.Description).HasMaxLength(ComplianceRequirement.DescriptionMaxLength).IsRequired();
        builder.Property(requirement => requirement.Industry).HasMaxLength(ComplianceRequirement.IndustryMaxLength).IsRequired();
        builder.Property(requirement => requirement.CreatedAtUtc).IsRequired();
        builder.HasIndex(requirement => requirement.Code).IsUnique();
    }
}

/// <summary>EF mapping of <see cref="ProductCompliance"/>.</summary>
public sealed class ProductComplianceConfiguration : IEntityTypeConfiguration<ProductCompliance>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProductCompliance> builder)
    {
        builder.ToTable("ProductCompliances");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.Status).IsRequired();
        builder.Property(link => link.CreatedAtUtc).IsRequired();
        builder.Property(link => link.UpdatedAtUtc).IsRequired();
        builder.HasIndex(link => new { link.ProductId, link.RequirementId }).IsUnique();
        builder.HasIndex(link => link.RequirementId);
    }
}
