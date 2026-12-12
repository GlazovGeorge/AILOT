using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

/// <summary>EF mapping of <see cref="GuaranteeFund"/>.</summary>
public sealed class GuaranteeFundConfiguration : IEntityTypeConfiguration<GuaranteeFund>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuaranteeFund> builder)
    {
        builder.ToTable("GuaranteeFunds");
        builder.HasKey(fund => fund.Id);
        builder.Property(fund => fund.BalanceKopecks).IsRequired();
        builder.Property(fund => fund.CreatedAtUtc).IsRequired();
        builder.Property(fund => fund.UpdatedAtUtc).IsRequired();
        builder.HasMany(fund => fund.Operations)
            .WithOne()
            .HasForeignKey(operation => operation.FundId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>EF mapping of <see cref="GuaranteeFundOperation"/>.</summary>
public sealed class GuaranteeFundOperationConfiguration : IEntityTypeConfiguration<GuaranteeFundOperation>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuaranteeFundOperation> builder)
    {
        builder.ToTable("GuaranteeFundOperations");
        builder.HasKey(operation => operation.Id);
        builder.Property(operation => operation.Kind).IsRequired();
        builder.Property(operation => operation.AmountKopecks).IsRequired();
        builder.Property(operation => operation.Reason).HasMaxLength(GuaranteeFundOperation.ReasonMaxLength).IsRequired();
        builder.Property(operation => operation.CreatedAtUtc).IsRequired();
        builder.HasIndex(operation => operation.CreatedAtUtc);
    }
}
