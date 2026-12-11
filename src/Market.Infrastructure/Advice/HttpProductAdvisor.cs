using Market.Application;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Advice;

/// <summary>
/// Каркас HTTP-клиента к службе подбора. Владелец пока не сообщил адрес, авторизацию и формат
/// ответа службы — тело намеренно не делает сетевого вызова и всегда отступает на поиск.
/// Регистрируется вместо <see cref="StubProductAdvisor"/>, когда задан <c>Advice:Address</c>
/// (см. <see cref="DependencyInjection.AddInfrastructure"/>). Разбор реального ответа дописывается
/// здесь же, когда контракт станет известен — до тех пор это заглушка, а не рабочая реализация.
/// </summary>
internal sealed class HttpProductAdvisor(HttpClient httpClient, ILogger<HttpProductAdvisor> logger) : IProductAdvisor
{
    public Task<AdviceResult> SuggestAsync(string request, CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "HttpProductAdvisor зарегистрирован для {BaseAddress}, но контракт службы ещё не реализован — отступление на поиск.",
            httpClient.BaseAddress);

        return Task.FromResult(new AdviceResult([], ServiceUnavailable: true));
    }
}
