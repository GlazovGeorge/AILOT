using System.Text.Json;
using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class SolutionProblemConfiguration : IEntityTypeConfiguration<SolutionProblem>
{
    private static readonly ValueConverter<List<ProblemMetric>, string> MetricsConverter =
        new(
            metrics => JsonSerializer.Serialize(metrics, (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<List<ProblemMetric>>(json, (JsonSerializerOptions?)null) ?? new List<ProblemMetric>(),
            new ConverterMappingHints(size: null));

    private static readonly ValueComparer<List<ProblemMetric>> MetricsComparer = new(
        (left, right) => (left == null && right == null) || (left != null && right != null && left.SequenceEqual(right)),
        list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
        list => list.ToList());

    public void Configure(EntityTypeBuilder<SolutionProblem> builder)
    {
        builder.ToTable("SolutionProblems");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProblemTypeId).IsRequired();
        builder.Property(x => x.Description)
            .HasMaxLength(2000)
            .IsRequired();
        builder.Property(x => x.Metrics)
            .HasConversion(MetricsConverter, MetricsComparer)
            .HasColumnType("jsonb")
            .IsRequired();

        // One link per problem per solution; the replace operation relies on the pair, not on the id.
        builder.HasIndex(x => new { x.ProductId, x.ProblemTypeId }).IsUnique();
        builder.HasIndex(x => x.ProblemTypeId);

        builder.HasOne(x => x.Product)
            .WithMany(product => product.SolvedProblems)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Problem)
            .WithMany()
            .HasForeignKey(x => x.ProblemTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
