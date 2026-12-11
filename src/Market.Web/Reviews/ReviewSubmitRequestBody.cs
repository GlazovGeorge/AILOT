namespace Market.Web.Reviews;

/// <summary>
/// Тело запроса <c>POST /reviews</c>. <see cref="Website"/> — honeypot: настоящий посетитель
/// это поле не видит и не заполняет (nullable — иначе ASP.NET Core неявно требует его заполнить).
/// </summary>
public sealed record ReviewSubmitRequestBody(int ProductId, string? Text, string? Website);
