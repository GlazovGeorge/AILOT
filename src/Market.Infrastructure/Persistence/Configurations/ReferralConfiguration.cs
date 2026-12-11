using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class ReferralProgramConfiguration : IEntityTypeConfiguration<ReferralProgram>
{
    public void Configure(EntityTypeBuilder<ReferralProgram> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(ReferralProgram.MaxNameLength).IsRequired().UseCollation("ru-RU-x-icu");
        builder.Property(x => x.Code).HasMaxLength(ReferralProgram.MaxCodeLength).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.VisitorSalt).HasMaxLength(64).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.FromUtc);
        builder.Property(x => x.ToUtc);
        builder.Property(x => x.AttributionDays).IsRequired();
        builder.Property(x => x.Comment).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.UseXminConcurrencyToken();
    }
}

internal sealed class ReferralVisitConfiguration : IEntityTypeConfiguration<ReferralVisit>
{
    public void Configure(EntityTypeBuilder<ReferralVisit> builder)
    {
        builder.HasKey(x => x.Id);

        // Переходы — статистика программы: удаление программы (в консоли его нет) унесло бы и их.
        builder.HasOne<ReferralProgram>().WithMany()
            .HasForeignKey(x => x.ReferralProgramId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        builder.HasIndex(x => new { x.ReferralProgramId, x.VisitorHash });

        builder.Property(x => x.VisitedAtUtc).IsRequired();
        builder.Property(x => x.VisitorHash).HasMaxLength(ReferralVisit.VisitorHashLength).IsFixedLength().IsRequired();
    }
}
