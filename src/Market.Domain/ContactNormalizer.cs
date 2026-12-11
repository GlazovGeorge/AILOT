namespace Market.Domain;

/// <summary>
/// Нормализация почты и телефона клиента — по нормализованным значениям консоль привязывает
/// заказы к клиентской записи (совпадение не зависит от регистра почты или формата телефона).
/// </summary>
public static class ContactNormalizer
{
    /// <summary>Почта в нижнем регистре без пробелов по краям; <c>null</c> — пустая осталась пустой.</summary>
    public static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return email.Trim().ToLowerInvariant();
    }

    /// <summary>Только цифры телефона; <c>null</c> — пустой или без единой цифры.</summary>
    public static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }
}
