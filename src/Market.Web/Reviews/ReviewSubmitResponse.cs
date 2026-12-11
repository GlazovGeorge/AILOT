namespace Market.Web.Reviews;

/// <summary>Ответ <c>POST /reviews</c>. <see cref="Error"/> — понятное покупателю сообщение, если не удалось.</summary>
public sealed record ReviewSubmitResponse(bool Succeeded, string? Error);
