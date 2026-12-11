namespace Market.Domain;

/// <summary>
/// Один переход по реферальной ссылке. Персональных данных нет: вместо адреса — хеш соли
/// программы и адреса (<see cref="ReferralProgram.VisitorSalt"/>), по нему считаются уникальные.
/// </summary>
public sealed class ReferralVisit
{
    /// <summary>Длина хеша посетителя — шестнадцатеричная строка.</summary>
    public const int VisitorHashLength = 32;

    private ReferralVisit()
    {
    }

    /// <exception cref="ArgumentException">Хеш посетителя не той длины.</exception>
    public ReferralVisit(int referralProgramId, DateTime visitedAtUtc, string visitorHash)
    {
        if (visitorHash is null || visitorHash.Length != VisitorHashLength)
        {
            throw new ArgumentException($"Хеш посетителя — ровно {VisitorHashLength} символа.", nameof(visitorHash));
        }

        ReferralProgramId = referralProgramId;
        VisitedAtUtc = visitedAtUtc;
        VisitorHash = visitorHash;
    }

    /// <summary>Идентификатор в БД.</summary>
    public long Id { get; private set; }

    /// <summary>Программа, по ссылке которой пришёл посетитель.</summary>
    public int ReferralProgramId { get; private set; }

    /// <summary>Момент перехода.</summary>
    public DateTime VisitedAtUtc { get; private set; }

    /// <summary>Хеш соли программы и адреса посетителя.</summary>
    public string VisitorHash { get; private set; } = string.Empty;
}
