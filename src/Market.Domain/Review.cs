namespace Market.Domain;

/// <summary>
/// Отзыв о товаре — только от вошедшего покупателя, публикация владельцем площадки. Рейтингов
/// и звёзд нет (не требовались). <see cref="AuthorName"/> — снимок имени на момент отправки,
/// не живая ссылка на профиль: правка имени в профиле не переписывает уже отправленные отзывы.
/// </summary>
public sealed class Review
{
    private Review()
    {
    }

    /// <summary>Создаёт отзыв в статусе <see cref="ReviewStatus.Pending"/>.</summary>
    /// <exception cref="ArgumentException">Имя автора или текст пустые, либо текст длиннее 2000 знаков.</exception>
    public Review(int productId, int customerId, string authorName, string text)
    {
        if (string.IsNullOrWhiteSpace(authorName))
        {
            throw new ArgumentException("Имя автора не может быть пустым.", nameof(authorName));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Текст отзыва не может быть пустым.", nameof(text));
        }

        if (text.Length > 2000)
        {
            throw new ArgumentException("Текст отзыва не может быть длиннее 2000 знаков.", nameof(text));
        }

        ProductId = productId;
        CustomerId = customerId;
        AuthorName = authorName;
        Text = text;
        Status = ReviewStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Товар, к которому относится отзыв.</summary>
    public int ProductId { get; private set; }

    /// <summary>
    /// Клиентская запись автора — <c>null</c>, если клиент с тех пор удалён (<see cref="Anonymize"/>).
    /// </summary>
    public int? CustomerId { get; private set; }

    /// <summary>Имя автора — снимок на момент отправки.</summary>
    public string AuthorName { get; private set; } = string.Empty;

    /// <summary>Текст отзыва — простой текст, без HTML.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Статус — ведёт модерация владельца.</summary>
    public ReviewStatus Status { get; private set; }

    /// <summary>Момент отправки.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Момент последнего решения модерации — <c>null</c>, пока отзыв не рассмотрен.</summary>
    public DateTime? ModeratedAtUtc { get; private set; }

    /// <summary>Кто последним принял решение модерации.</summary>
    public string? ModeratedByUserName { get; private set; }

    /// <summary>Публикует отзыв — становится виден на витрине.</summary>
    public void Publish(string moderatorUserName)
    {
        Status = ReviewStatus.Published;
        ModeratedAtUtc = DateTime.UtcNow;
        ModeratedByUserName = moderatorUserName;
    }

    /// <summary>Скрывает отзыв с витрины — остаётся в консоли.</summary>
    public void Hide(string moderatorUserName)
    {
        Status = ReviewStatus.Hidden;
        ModeratedAtUtc = DateTime.UtcNow;
        ModeratedByUserName = moderatorUserName;
    }

    /// <summary>
    /// Псевдонимизирует отзыв при удалении клиентской записи автора — имя заменяется на
    /// «Покупатель», привязка к клиенту снимается; текст и статус не меняются.
    /// </summary>
    public void Anonymize()
    {
        AuthorName = "Покупатель";
        CustomerId = null;
    }
}
