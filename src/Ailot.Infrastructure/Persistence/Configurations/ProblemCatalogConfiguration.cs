using System.Text.Json;
using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class ProblemAreaConfiguration : IEntityTypeConfiguration<ProblemArea>
{
    public void Configure(EntityTypeBuilder<ProblemArea> builder)
    {
        builder.ToTable("ProblemAreas");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(x => x.DisplayOrder)
            .IsRequired();

        builder.HasIndex(x => x.Name)
            .IsUnique();
    }
}

internal sealed class ProblemTypeConfiguration : IEntityTypeConfiguration<ProblemType>
{
    private static readonly ValueConverter<List<string>, string> IndicatorsConverter =
        new(
            indicators => JsonSerializer.Serialize(indicators, (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>(),
            new ConverterMappingHints(size: null));

    private static readonly ValueComparer<List<string>> IndicatorsComparer = new(
        (left, right) => (left == null && right == null) || (left != null && right != null && left.SequenceEqual(right)),
        list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode(StringComparison.Ordinal))),
        list => list.ToList());

    public void Configure(EntityTypeBuilder<ProblemType> builder)
    {
        builder.ToTable("ProblemTypes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Key)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(x => x.Description)
            .HasMaxLength(2000)
            .IsRequired();
        builder.Property(x => x.DefaultIndicators)
            .HasConversion(IndicatorsConverter, IndicatorsComparer)
            .HasColumnType("jsonb")
            .IsRequired();
        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.HasIndex(x => x.Key)
            .IsUnique();
        builder.HasIndex(x => x.ProblemAreaId);

        builder.HasOne(x => x.Area)
            .WithMany(area => area.Problems)
            .HasForeignKey(x => x.ProblemAreaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
