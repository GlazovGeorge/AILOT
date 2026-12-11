using Market.Infrastructure.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class BackgroundJobConfiguration : IEntityTypeConfiguration<BackgroundJob>
{
    public void Configure(EntityTypeBuilder<BackgroundJob> builder)
    {
        builder.ToTable("BackgroundJobs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Parameters).IsRequired();
        builder.Property(x => x.Progress).IsRequired();
        builder.Property(x => x.QueuedAtUtc).IsRequired();
        builder.Property(x => x.AuthorUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.ResultFileName).HasMaxLength(260);

        // Захват свободной записи воркером ("FOR UPDATE SKIP LOCKED") и список консоли фильтруют
        // по этому же столбцу — без индекса оба упёрлись бы в полное сканирование по мере роста очереди.
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.QueuedAtUtc);
    }
}
