using Market.Domain;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// Одна строка очереди фоновых операций — служебная сущность платформы, не предметная
/// область, тем же приёмом, что <see cref="ConsoleAdmin.AuditEntry"/>.
/// </summary>
public sealed class BackgroundJob
{
    public int Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public BackgroundJobStatus Status { get; set; }

    /// <summary>Параметры операции в JSON — без персональных данных, только то, что нужно для повторного запуска.</summary>
    public string Parameters { get; set; } = string.Empty;

    public int Progress { get; set; }

    public DateTime QueuedAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? FinishedAtUtc { get; set; }

    public string AuthorUserId { get; set; } = string.Empty;

    /// <summary>Имя файла результата в каталоге <c>JobFilesOptions</c> — без пути, только имя.</summary>
    public string? ResultFileName { get; set; }

    /// <summary>Сообщение об ошибке для UI — без стека, для читателя карточки, не для отладки.</summary>
    public string? Error { get; set; }
}
