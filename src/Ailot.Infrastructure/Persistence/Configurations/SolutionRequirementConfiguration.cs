using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class SolutionRequirementConfiguration : IEntityTypeConfiguration<SolutionRequirement>
{
    public void Configure(EntityTypeBuilder<SolutionRequirement> builder)
    {
        builder.ToTable("SolutionRequirements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Kind)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.Text)
            .HasMaxLength(500)
            .IsRequired();
        builder.Property(x => x.DisplayOrder)
            .IsRequired();

        builder.HasIndex(x => x.ProductId);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
