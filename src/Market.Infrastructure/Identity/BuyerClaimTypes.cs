namespace Market.Infrastructure.Identity;

/// <summary>
/// Имя claim-а, в который регистрация покупателя кладёт введённое имя — единственное место, откуда
/// подтверждение почты берёт его для новой клиентской записи (страница подтверждения получает
/// в адресе только идентификатор учётной записи и токен, не форму регистрации).
/// </summary>
internal static class BuyerClaimTypes
{
    public const string Name = "market:buyer-name";

    /// <summary>
    /// Реферальная программа, по ссылке которой пришёл покупатель: клиентской записи до
    /// подтверждения почты ещё нет, поэтому отметка ждёт подтверждения здесь.
    /// </summary>
    public const string ReferralProgram = "market:referral-program";
}
