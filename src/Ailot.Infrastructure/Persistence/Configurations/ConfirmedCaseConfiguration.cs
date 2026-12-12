using Ailot.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ailot.Infrastructure.Persistence.Configurations;

internal sealed class ConfirmedCaseConfiguration : IEntityTypeConfiguration<ConfirmedCase>
{
    public void Configure(EntityTypeBuilder<ConfirmedCase> builder)
    {
        builder.ToTable("ConfirmedCases");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(ConfirmedCase.TitleMaxLength)
            .IsRequired();
        builder.Property(x => x.Result)
            .HasMaxLength(ConfirmedCase.ResultMaxLength)
            .IsRequired();
        builder.Property(x => x.Term)
            .HasMaxLength(ConfirmedCase.TermMaxLength)
            .IsRequired();
        builder.Property(x => x.ExecutorUserId)
            .HasMaxLength(450)
            .IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.HasIndex(x => x.ExecutorUserId);
    }
}
