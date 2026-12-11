using System.Security.Cryptography;
using System.Text;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Referrals;

/// <summary>
/// Реферальные программы: учёт перехода (витрина) и ведение со статистикой (консоль). Один класс
/// на обе стороны — у них одна таблица и одно правило хеша посетителя.
/// </summary>
internal sealed class ReferralService(MarketDbContext db, IAuditLog auditLog) : IReferralTracker, IReferralAdminService
{
    /// <summary>Длина выпускаемого кода — с запасом над <see cref="ReferralProgram.MinCodeLength"/>.</summary>
    private const int IssuedCodeLength = 20;

    private const string CodeAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

    public async Task<ReferralVisitAccepted?> RecordVisitAsync(
        string code, string? remoteAddress, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(code) || code.Length > ReferralProgram.MaxCodeLength)
        {
            return null;
        }

        var program = await db.ReferralPrograms.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == code, cancellationToken);
        var now = DateTime.UtcNow;
        if (program is null || !program.IsOpenAt(now))
        {
            return null;
        }

        db.ReferralVisits.Add(new ReferralVisit(program.Id, now, VisitorHash(program.VisitorSalt, remoteAddress)));
        await db.SaveChangesAsync(cancellationToken);

        return new ReferralVisitAccepted(program.Code, program.AttributionDays);
    }

    public async Task<int?> ResolveProgramIdAsync(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(code) || code.Length > ReferralProgram.MaxCodeLength)
        {
            return null;
        }

        return await db.ReferralPrograms.AsNoTracking()
            .Where(p => p.Code == code)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReferralProgramItem>> ListAsync(CancellationToken cancellationToken) =>
        await ProjectItems(db.ReferralPrograms.AsNoTracking().OrderByDescending(p => p.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<ReferralProgramItem?> GetAsync(int id, CancellationToken cancellationToken) =>
        await ProjectItems(db.ReferralPrograms.AsNoTracking().Where(p => p.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ReferralOperationResult> CreateAsync(
        ReferralProgramInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        ReferralProgram program;
        try
        {
            program = new ReferralProgram(
                input.Name, NewCode(), NewSalt(), input.AttributionDays, input.FromUtc, input.ToUtc, input.Comment,
                DateTime.UtcNow);
        }
        catch (ArgumentException ex)
        {
            return ReferralOperationResult.Failure(UserMessage(ex));
        }

        db.ReferralPrograms.Add(program);
        await db.SaveChangesAsync(cancellationToken);
        await AuditAsync(actingUserId, actingUserName, "ReferralCreate", program, "заведена", cancellationToken);

        return ReferralOperationResult.CreatedResult(program.Id);
    }

    public Task<ReferralOperationResult> UpdateAsync(
        int id, ReferralProgramInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyAsync(
            id, p => p.Update(input.Name, input.AttributionDays, input.FromUtc, input.ToUtc, input.Comment),
            actingUserId, actingUserName, "ReferralUpdate", "изменена", cancellationToken);

    public Task<ReferralOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyAsync(id, p => p.Activate(), actingUserId, actingUserName, "ReferralActivate", "включена", cancellationToken);

    public Task<ReferralOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyAsync(id, p => p.Deactivate(), actingUserId, actingUserName, "ReferralDeactivate", "выключена", cancellationToken);

    public Task<ReferralOperationResult> ReissueCodeAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyAsync(
            id, p => p.ReissueCode(NewCode()), actingUserId, actingUserName, "ReferralReissueCode",
            "код перевыпущен, прежние ссылки не работают", cancellationToken);

    /// <summary>
    /// Хеш соли программы и адреса: уникальные переходы считаются по нему, адрес не хранится.
    /// Половина SHA-256 — для счёта уникальных хватает с запасом.
    /// </summary>
    internal static string VisitorHash(string salt, string? remoteAddress)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(salt + "|" + (remoteAddress ?? string.Empty)));
        return Convert.ToHexStringLower(bytes)[..ReferralVisit.VisitorHashLength];
    }

    private IQueryable<ReferralProgramItem> ProjectItems(IQueryable<ReferralProgram> programs) =>
        programs.Select(p => new ReferralProgramItem(
            p.Id, p.Name, p.Code, p.IsActive, p.FromUtc, p.ToUtc, p.AttributionDays, p.Comment,
            db.ReferralVisits.Count(v => v.ReferralProgramId == p.Id),
            db.ReferralVisits.Where(v => v.ReferralProgramId == p.Id).Select(v => v.VisitorHash).Distinct().Count(),
            db.Customers.Count(c => c.ReferralProgramId == p.Id),
            db.Sellers.Count(s => s.ReferralProgramId == p.Id)));

    private async Task<ReferralOperationResult> ApplyAsync(
        int id, Action<ReferralProgram> change, string actingUserId, string actingUserName, string auditAction,
        string auditText, CancellationToken cancellationToken)
    {
        var program = await db.ReferralPrograms.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null)
        {
            return ReferralOperationResult.Failure("Программа не найдена.");
        }

        try
        {
            change(program);
        }
        catch (ArgumentException ex)
        {
            db.Entry(program).State = EntityState.Detached;
            return ReferralOperationResult.Failure(UserMessage(ex));
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(program).State = EntityState.Detached;
            return ReferralOperationResult.Failure("Программа изменена другим пользователем — откройте её заново.");
        }

        await AuditAsync(actingUserId, actingUserName, auditAction, program, auditText, cancellationToken);
        return ReferralOperationResult.Success();
    }

    private Task AuditAsync(
        string actingUserId, string actingUserName, string action, ReferralProgram program, string text,
        CancellationToken cancellationToken) =>
        auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, action, "ReferralProgram", program.Id.ToString(),
                $"Реферальная программа «{program.Name}» {text}"),
            cancellationToken);

    private static string NewCode() => RandomNumberGenerator.GetString(CodeAlphabet, IssuedCodeLength);

    private static string NewSalt() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    /// <summary>Текст для человека — без приписки « (Parameter 'имя')» к сообщению домена.</summary>
    private static string UserMessage(ArgumentException ex) =>
        ex.ParamName is { } paramName && ex.Message.EndsWith($" (Parameter '{paramName}')", StringComparison.Ordinal)
            ? ex.Message[..^$" (Parameter '{paramName}')".Length]
            : ex.Message;
}
