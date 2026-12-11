namespace Market.Domain;

/// <summary>
/// Контакты покупателя на оформлении — имя, телефон, почта обязательны, комментарий нет
/// (форма без регистрации: адреса и способа доставки платформа не хранит, их согласует продавец).
/// </summary>
public sealed class CustomerContact
{
    private CustomerContact()
    {
    }

    /// <summary>Создаёт контакты. Валиден только целиком — частично заполненных контактов не бывает.</summary>
    /// <exception cref="ArgumentException">Имя, телефон или почта пустые.</exception>
    public CustomerContact(string name, string phone, string email, string comment)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Имя покупателя не может быть пустым.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Телефон покупателя не может быть пустым.", nameof(phone));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Почта покупателя не может быть пустой.", nameof(email));
        }

        Name = name;
        Phone = phone;
        Email = email;
        Comment = comment;
    }

    /// <summary>Имя покупателя.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Телефон покупателя.</summary>
    public string Phone { get; private set; } = string.Empty;

    /// <summary>Почта покупателя.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>Комментарий к заказу — необязательный.</summary>
    public string Comment { get; private set; } = string.Empty;
}
