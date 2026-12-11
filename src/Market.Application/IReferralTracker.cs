namespace Market.Application;

/// <summary>
/// Учёт перехода по реферальной ссылке и поиск программы для засчёта регистрации — витринная
/// сторона реферальных программ. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IReferralTracker
{
    /// <summary>
    /// Записывает переход по коду, если программа с таким кодом действует сейчас; адрес посетителя
    /// хранится только хешем с солью программы. Неизвестный код или недействующая программа —
    /// <c>null</c>, ничего не пишется.
    /// </summary>
    Task<ReferralVisitAccepted?> RecordVisitAsync(string code, string? remoteAddress, CancellationToken cancellationToken);

    /// <summary>
    /// Программа, которой засчитывается регистрация, — по коду из отметки посетителя. Программа,
    /// выключенная после перехода, регистрацию всё равно получает: срок атрибуции уже дал отметке
    /// её срок жизни. Неизвестный код — <c>null</c>.
    /// </summary>
    Task<int?> ResolveProgramIdAsync(string? code, CancellationToken cancellationToken);
}

/// <summary>Переход принят: код для отметки посетителя и срок её жизни.</summary>
public sealed record ReferralVisitAccepted(string Code, int AttributionDays);
