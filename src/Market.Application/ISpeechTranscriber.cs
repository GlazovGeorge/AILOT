namespace Market.Application;

/// <summary>
/// Внешняя служба серверного распознавания речи — запасной путь там, где браузер не умеет
/// распознавать сам. Наш код аудио не хранит и не анализирует — только шлёт наружу и получает
/// текст обратно.
/// </summary>
public interface ISpeechTranscriber
{
    /// <summary>Распознанный текст или признак недоступности; исключений наружу не бросает.</summary>
    Task<TranscriptionResult> TranscribeAsync(Stream audio, CancellationToken cancellationToken);
}

/// <summary>Ответ службы распознавания. Пустой текст при <c>ServiceUnavailable: true</c> — недоступность, не ошибка.</summary>
public sealed record TranscriptionResult(string Text, bool ServiceUnavailable);
