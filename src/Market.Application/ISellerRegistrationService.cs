namespace Market.Application;

/// <summary>
/// Заявка продавца на регистрацию: заводит учётную запись и продавца в состоянии <c>Pending</c>.
/// Ничего не знает про HTTP и про то, как строится ссылка подтверждения — токен для неё выдаёт,
/// письмо собирает и отправляет вызывающая сторона.
/// </summary>
public interface ISellerRegistrationService
{
    /// <param name="referralProgramId">Программа, по ссылке которой пришла заявка; засчитывается сразу.</param>
    Task<SellerRegistrationResult> RegisterAsync(
        string sellerName, string email, string password, string description, int? referralProgramId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Результат заявки. <see cref="AccountCreated"/> — <c>false</c>, когда адрес уже занят: по требованию
/// анти-энумерации это не ошибка, вызывающая сторона показывает тот же ответ, что при успехе,
/// и ничего не отправляет повторно. <see cref="ValidationErrors"/> — только настоящие проблемы
/// нового ввода (например, пароль не прошёл требования), не связанные с занятостью адреса.
/// </summary>
public sealed record SellerRegistrationResult(
    bool AccountCreated, string? UserId, string? EmailConfirmationToken, IReadOnlyList<string> ValidationErrors);
