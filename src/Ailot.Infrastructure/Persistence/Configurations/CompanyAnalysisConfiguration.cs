using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class CompanyAnalysisConfiguration : IEntityTypeConfiguration<CompanyAnalysis>
{
    public void Configure(EntityTypeBuilder<CompanyAnalysis> builder)
    {
        builder.ToTable("CompanyAnalyses");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InputText)
            .HasMaxLength(CompanyAnalysis.InputTextMaxLength)
            .IsRequired();
        builder.Property(x => x.InputKind)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        // The three JSON columns are serialized by the application; the database only stores them.
        // jsonb (not text) keeps them valid JSON by construction and lets a future report query them.
        builder.Property(x => x.CandidatesJson).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.ConfirmedCompanyJson).HasColumnType("jsonb");
        builder.Property(x => x.ResultJson).HasColumnType("jsonb");

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();
        builder.Property(x => x.Progress).IsRequired();
        builder.Property(x => x.Error).HasMaxLength(CompanyAnalysis.ErrorMaxLength);

        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.Property(x => x.ExpiresAtUtc).IsRequired();

        // The worker polls by state and takes the oldest operation first; the expiry sweep filters by
        // the expiry moment. Both are indexed, or either turns into a full table scan as rows grow.
        builder.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        builder.HasIndex(x => x.ExpiresAtUtc);

        // A retry and the worker can touch one session at the same time; the token turns the silent
        // last-writer-wins into a concurrency exception the caller can report.
        builder.UseXminConcurrencyToken();
    }
}
