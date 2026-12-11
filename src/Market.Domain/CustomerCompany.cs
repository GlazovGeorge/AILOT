namespace Market.Domain;

/// <summary>Юрлицо клиента — название и ИНН (10 цифр у организации, 12 у ИП).</summary>
public sealed class CustomerCompany
{
    private CustomerCompany()
    {
    }

    /// <summary>Создаёт юрлицо, привязанное к клиенту.</summary>
    /// <exception cref="ArgumentException">Название пустое или ИНН не из 10/12 цифр.</exception>
    public CustomerCompany(int customerId, string name, string inn)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название юрлица не может быть пустым.", nameof(name));
        }

        if (!IsValidInn(inn))
        {
            throw new ArgumentException("ИНН должен состоять из 10 или 12 цифр.", nameof(inn));
        }

        CustomerId = customerId;
        Name = name;
        Inn = inn;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор клиента-владельца.</summary>
    public int CustomerId { get; private set; }

    /// <summary>Название юрлица.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>ИНН — 10 цифр у организации, 12 у ИП.</summary>
    public string Inn { get; private set; } = string.Empty;

    /// <summary>Момент создания записи.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Обновляет название и ИНН.</summary>
    /// <exception cref="ArgumentException">Название пустое или ИНН не из 10/12 цифр.</exception>
    public void UpdateDetails(string name, string inn)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название юрлица не может быть пустым.", nameof(name));
        }

        if (!IsValidInn(inn))
        {
            throw new ArgumentException("ИНН должен состоять из 10 или 12 цифр.", nameof(inn));
        }

        Name = name;
        Inn = inn;
    }

    private static bool IsValidInn(string? inn) =>
        !string.IsNullOrEmpty(inn) && (inn.Length == 10 || inn.Length == 12) && inn.All(char.IsDigit);
}
