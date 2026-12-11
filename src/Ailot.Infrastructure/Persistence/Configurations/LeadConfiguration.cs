using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="Lead"/>.</summary>
public sealed class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Lead> builder)
    {
        builder.ToTable("Leads");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Email).HasMaxLength(320).IsRequired();
        builder.Property(l => l.Source).HasMaxLength(100).IsRequired();
        builder.Property(l => l.CreatedAtUtc).IsRequired();
        builder.HasIndex(l => l.Email);
    }
}
