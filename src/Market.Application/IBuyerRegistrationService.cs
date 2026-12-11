namespace Market.Application;

/// <summary>
/// Регистрация покупателя: заводит учётную запись Identity с ролью <c>Buyer</c>. Клиентскую
/// запись CRM не трогает — привязка или создание происходит при подтверждении почты
/// (<see cref="IBuyerAccountService.LinkOrCreateCustomerAsync"/>), не здесь: незавершённая
/// регистрация не должна оставлять клиентских записей.
/// </summary>
public interface IBuyerRegistrationService
{
    /// <param name="referralProgramId">
    /// Программа, по ссылке которой пришёл покупатель; регистрация засчитывается ей при подтверждении почты.
    /// </param>
    Task<BuyerRegistrationResult> RegisterAsync(
        string name, string email, string password, int? referralProgramId, CancellationToken cancellationToken);
}

/// <summary>
/// Результат регистрации. <see cref="AccountCreated"/> — <c>false</c>, когда адрес уже занят: по
/// требованию анти-энумерации это не ошибка, вызывающая сторона показывает тот же ответ, что при
/// успехе, и ничего не отправляет повторно. <see cref="ValidationErrors"/> — только настоящие
/// проблемы нового ввода, не связанные с занятостью адреса.
/// </summary>
public sealed record BuyerRegistrationResult(
    bool AccountCreated, string? UserId, string? EmailConfirmationToken, IReadOnlyList<string> ValidationErrors);
