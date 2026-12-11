namespace Market.Application;

/// <summary>
/// Отправка почты. Один контракт на всё: подтверждение адреса и решение по заявке продавца,
/// позже — уведомления о заказах. Без настроек сервера работает журналирующая заглушка.
/// </summary>
public interface IEmailSender
{
    /// <summary>Отправляет письмо. Исключений наружу не бросает: неудача — <c>false</c> и запись в лог.</summary>
    Task<bool> SendAsync(string toAddress, string subject, string bodyHtml, CancellationToken cancellationToken);
}
