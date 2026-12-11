namespace Market.Application;

/// <summary>
/// Учётная запись покупателя поверх Identity: привязка к клиентской записи CRM при подтверждении
/// почты, профиль (имя/телефон) и самостоятельное удаление. Регистрацией, входом и сменой пароля
/// не занимается — это отдельные, уже существующие страницы.
/// </summary>
public interface IBuyerAccountService
{
    /// <summary>
    /// При подтверждении почты: находит клиентскую запись по нормализованной почте и привязывает
    /// к ней учётную запись, либо заводит новую (имя — из формы регистрации) с согласием на дату
    /// регистрации. Гостевые заказы на эту почту уже привязаны к найденному клиенту отдельным
    /// механизмом — здесь не переносятся.
    /// </summary>
    Task LinkOrCreateCustomerAsync(string userId, CancellationToken cancellationToken);

    /// <summary>Профиль для страницы «Аккаунт» — <c>null</c>, если привязанной клиентской записи ещё нет.</summary>
    Task<BuyerProfile?> GetProfileAsync(string userId, CancellationToken cancellationToken);

    /// <summary>Обновляет имя и телефон привязанной клиентской записи.</summary>
    Task<BuyerAccountResult> UpdateProfileAsync(
        string userId, string name, string? phone, CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет клиентскую запись покупателя тем же приёмом, что удаление клиента в консоли:
    /// заказы остаются снимком контактов, привязка к записи снимается правилом БД
    /// (<c>ON DELETE SET NULL</c>). Учётную запись Identity не трогает — это отдельный шаг вызывающей
    /// стороны.
    /// </summary>
    Task DeleteCustomerAsync(string userId, CancellationToken cancellationToken);
}

/// <summary>Профиль покупателя. Почта — только для чтения, она и есть привязка к учётной записи.</summary>
/// <param name="Id">Идентификатор клиентской записи — оформление берёт его из сессии, не из формы.</param>
/// <param name="ConsentAtUtc">Момент согласия на обработку данных, данного при регистрации.</param>
/// <summary>
/// Профиль вошедшего покупателя. <paramref name="IsBlocked"/> — клиентская запись заблокирована
/// консолью: оформление под учётной записью отклоняется.
/// </summary>
public sealed record BuyerProfile(string Name, string? Email, string? Phone, int Id, DateTime? ConsentAtUtc, bool IsBlocked);

/// <summary>Результат операции с профилем покупателя.</summary>
public sealed record BuyerAccountResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static BuyerAccountResult Success() => new(true, []);

    public static BuyerAccountResult Failure(string error) => new(false, [error]);
}
