namespace Market.Domain;

/// <summary>
/// Вопрос покупателя о товаре с ответом продавца — без модерации: виден сразу,
/// владелец может удалить его из консоли. Вошедший покупатель задаёт вопрос по учётной записи
/// (<see cref="CustomerId"/>), гость — именем и почтой; почта нигде не показывается, нужна
/// только как контакт на случай будущей связи, не для витрины.
/// </summary>
public sealed class ProductQuestion
{
    /// <summary>Наибольшая длина текста вопроса.</summary>
    public const int MaxTextLength = 1000;

    private ProductQuestion()
    {
    }

    /// <summary>Создаёт вопрос. <paramref name="customerId"/> — <c>null</c> у гостя.</summary>
    /// <exception cref="ArgumentException">
    /// Имя или текст пустые, текст длиннее <see cref="MaxTextLength"/>, либо гость не указал почту.
    /// </exception>
    public ProductQuestion(int productId, int? customerId, string authorName, string authorEmail, string text)
    {
        if (string.IsNullOrWhiteSpace(authorName))
        {
            throw new ArgumentException("Имя не может быть пустым.", nameof(authorName));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Вопрос не может быть пустым.", nameof(text));
        }

        if (text.Length > MaxTextLength)
        {
            throw new ArgumentException($"Вопрос — не длиннее {MaxTextLength} знаков.", nameof(text));
        }

        if (customerId is null && string.IsNullOrWhiteSpace(authorEmail))
        {
            throw new ArgumentException("Гость должен указать почту для связи.", nameof(authorEmail));
        }

        ProductId = productId;
        CustomerId = customerId;
        AuthorName = authorName;
        AuthorEmail = authorEmail;
        Text = text;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор товара, к которому задан вопрос.</summary>
    public int ProductId { get; private set; }

    /// <summary>Клиентская запись вошедшего покупателя — <c>null</c> у гостя.</summary>
    public int? CustomerId { get; private set; }

    /// <summary>Имя спрашивающего — снимок на момент вопроса.</summary>
    public string AuthorName { get; private set; } = string.Empty;

    /// <summary>Почта гостя — не показывается на витрине, только контакт для площадки.</summary>
    public string AuthorEmail { get; private set; } = string.Empty;

    /// <summary>Текст вопроса.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Момент, когда вопрос задан.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Ответ продавца — пусто, пока не отвечено.</summary>
    public string Answer { get; private set; } = string.Empty;

    /// <summary>Момент ответа — <c>null</c>, пока не отвечено.</summary>
    public DateTime? AnsweredAtUtc { get; private set; }

    /// <summary>Отвечено ли на вопрос.</summary>
    public bool IsAnswered => AnsweredAtUtc is not null;

    /// <summary>Записывает ответ продавца — заменяет прежний, если уже отвечено.</summary>
    /// <exception cref="ArgumentException">Ответ пустой.</exception>
    public void SetAnswer(string answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new ArgumentException("Ответ не может быть пустым.", nameof(answer));
        }

        Answer = answer;
        AnsweredAtUtc = DateTime.UtcNow;
    }
}
