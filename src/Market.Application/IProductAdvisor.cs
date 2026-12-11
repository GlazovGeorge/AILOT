namespace Market.Application;

/// <summary>
/// Внешняя служба подбора товаров по свободному запросу («для чего нужно устройство»).
/// Наш код в подборе не участвует — только шлёт запрос и промпт наружу и получает артикулы.
/// </summary>
public interface IProductAdvisor
{
    /// <summary>Артикулы по убыванию пригодности; исключений наружу не бросает.</summary>
    Task<AdviceResult> SuggestAsync(string request, CancellationToken cancellationToken);
}

/// <summary>Ответ службы подбора. Пустой список артикулов — допустимый ответ, не ошибка.</summary>
public sealed record AdviceResult(IReadOnlyList<string> Articles, bool ServiceUnavailable);
