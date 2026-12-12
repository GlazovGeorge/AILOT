namespace Ailot.Web.Questions;

/// <summary>Ответ <c>POST /questions</c>.</summary>
public sealed record QuestionAskResponse(bool Succeeded, string? Error);
