namespace Market.Application;

/// <summary>
/// Оформление отклонено из-за промокода — слово не найдено, код недействителен или его лимит
/// исчерпан прямо в момент записи. Сообщение — для покупателя, у поля «Промокод».
/// </summary>
public sealed class PromoCodeRejectedException(string message) : InvalidOperationException(message);
