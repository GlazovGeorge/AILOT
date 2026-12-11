namespace Market.Web.Questions;

/// <summary>
/// Тело запроса <c>POST /questions</c>. <see cref="Website"/> — honeypot, тем же приёмом, что
/// <c>ReviewSubmitRequestBody</c>. <see cref="Name"/>/<see cref="Email"/> — только для гостя;
/// вошедший покупатель задаёт вопрос по учётной записи, поля формы для него сервер игнорирует.
/// </summary>
public sealed record QuestionAskRequestBody(int ProductId, string? Text, string? Name, string? Email, string? Website);
