using Market.Application;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Voice;

/// <summary>
/// Каркас HTTP-клиента к службе серверного распознавания речи. Владелец пока не сообщил адрес
/// и формат запроса/ответа службы — тело намеренно не делает сетевого вызова и всегда отступает
/// (браузерный ввод текстом остаётся рабочим). Регистрируется, только когда задан <c>Voice:Address</c>
/// (см. <see cref="DependencyInjection.AddInfrastructure"/>); без адреса служба вообще не
/// регистрируется — вызывать её пока некому: эндпойнт, ограничения загрузки и согласованный
/// с владельцем текст уведомления — отдельная работа поверх этого каркаса.
/// </summary>
internal sealed class HttpSpeechTranscriber(HttpClient httpClient, ILogger<HttpSpeechTranscriber> logger) : ISpeechTranscriber
{
    public Task<TranscriptionResult> TranscribeAsync(Stream audio, CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "HttpSpeechTranscriber зарегистрирован для {BaseAddress}, но контракт службы ещё не реализован — распознавание недоступно.",
            httpClient.BaseAddress);

        return Task.FromResult(new TranscriptionResult(string.Empty, ServiceUnavailable: true));
    }
}
