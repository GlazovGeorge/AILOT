using Market.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Market.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne<Product>().WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasIndex(x => x.ProductId);

        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        // Один отзыв на пару «товар/клиент» — второй отзыв того же покупателя на тот же товар
        // отклоняет уже сервис (понятная ошибка), индекс — страховка на уровне БД. NULL в
        // CustomerId (отзыв псевдонимизирован) не участвует в уникальности — это ожидаемо:
        // прошлые отзывы после удаления клиента не должны блокировать друг друга.
        builder.HasIndex(x => new { x.ProductId, x.CustomerId }).IsUnique();

        builder.Property(x => x.AuthorName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Text).HasMaxLength(2000).IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.HasIndex(x => x.Status);

        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.ModeratedAtUtc);
        builder.Property(x => x.ModeratedByUserName).HasMaxLength(200);

        builder.UseXminConcurrencyToken();
    }
}
