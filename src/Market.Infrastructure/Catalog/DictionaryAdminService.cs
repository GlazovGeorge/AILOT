using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IDictionaryAdminService"/>
internal sealed class DictionaryAdminService(MarketDbContext db, IAuditLog auditLog) : IDictionaryAdminService
{
    public async Task<IReadOnlyList<DictionarySummary>> ListAsync(CancellationToken cancellationToken) =>
        await db.Dictionaries.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DictionarySummary(d.Id, d.Key, d.Name, d.Values.Count))
            .ToListAsync(cancellationToken);

    public async Task<DictionaryDetails?> GetAsync(int dictionaryId, CancellationToken cancellationToken)
    {
        var dictionary = await db.Dictionaries.AsNoTracking()
            .Include(d => d.Values)
            .FirstOrDefaultAsync(d => d.Id == dictionaryId, cancellationToken);
        if (dictionary is null)
        {
            return null;
        }

        var valueIds = dictionary.Values.Select(v => v.Id).ToList();
        var usageCounts = await db.ProductParameters.AsNoTracking()
            .Where(p => valueIds.Contains(p.CharacteristicId))
            .GroupBy(p => p.CharacteristicId)
            .Select(g => new { CharacteristicId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CharacteristicId, x => x.Count, cancellationToken);

        var values = dictionary.Values
            .OrderBy(v => v.Order)
            .Select(v => new DictionaryValueItem(v.Id, v.Value, v.Order, v.IsActive, usageCounts.GetValueOrDefault(v.Id)))
            .ToList();

        return new DictionaryDetails(dictionary.Id, dictionary.Key, dictionary.Name, values);
    }

    public async Task<DictionaryOperationResult> AddValueAsync(
        int dictionaryId, string value, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var dictionary = await LoadDictionaryAsync(dictionaryId, cancellationToken);
        if (dictionary is null)
        {
            return DictionaryOperationResult.Failure("Словарь не найден.");
        }

        DictionaryValue added;
        try
        {
            added = dictionary.AddValue(value);
        }
        catch (ArgumentException ex)
        {
            return DictionaryOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "DictionaryValueAdd", "Dictionary", dictionary.Id.ToString(),
                $"Словарь «{dictionary.Name}»: значение «{added.Value}» добавлено"),
            cancellationToken);
        return DictionaryOperationResult.Success();
    }

    public async Task<DictionaryOperationResult> RenameValueAsync(
        int dictionaryId, int valueId, string value, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var found = await FindValueAsync(dictionaryId, valueId, cancellationToken);
        if (found is null)
        {
            return DictionaryOperationResult.Failure("Значение не найдено.");
        }

        var (dictionary, dictionaryValue) = found.Value;
        try
        {
            dictionaryValue.Rename(value);
        }
        catch (ArgumentException ex)
        {
            return DictionaryOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "DictionaryValueRename", "Dictionary", dictionaryId.ToString(),
                $"Словарь «{dictionary.Name}»: значение переименовано в «{value}»"),
            cancellationToken);
        return DictionaryOperationResult.Success();
    }

    public Task<DictionaryOperationResult> ActivateValueAsync(
        int dictionaryId, int valueId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(dictionaryId, valueId, active: true, actingUserId, actingUserName, cancellationToken);

    public Task<DictionaryOperationResult> DeactivateValueAsync(
        int dictionaryId, int valueId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(dictionaryId, valueId, active: false, actingUserId, actingUserName, cancellationToken);

    private async Task<DictionaryOperationResult> SetActiveAsync(
        int dictionaryId, int valueId, bool active, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var found = await FindValueAsync(dictionaryId, valueId, cancellationToken);
        if (found is null)
        {
            return DictionaryOperationResult.Failure("Значение не найдено.");
        }

        var (dictionary, dictionaryValue) = found.Value;
        if (active)
        {
            dictionaryValue.Activate();
        }
        else
        {
            dictionaryValue.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, active ? "DictionaryValueActivate" : "DictionaryValueDeactivate",
                "Dictionary", dictionaryId.ToString(),
                $"Словарь «{dictionary.Name}»: значение «{dictionaryValue.Value}» {(active ? "включено" : "выключено")}"),
            cancellationToken);
        return DictionaryOperationResult.Success();
    }

    public Task<DictionaryOperationResult> MoveValueUpAsync(int dictionaryId, int valueId, CancellationToken cancellationToken) =>
        SwapAsync(dictionaryId, valueId, direction: -1, cancellationToken);

    public Task<DictionaryOperationResult> MoveValueDownAsync(int dictionaryId, int valueId, CancellationToken cancellationToken) =>
        SwapAsync(dictionaryId, valueId, direction: 1, cancellationToken);

    private async Task<DictionaryOperationResult> SwapAsync(
        int dictionaryId, int valueId, int direction, CancellationToken cancellationToken)
    {
        var dictionary = await LoadDictionaryAsync(dictionaryId, cancellationToken);
        if (dictionary is null)
        {
            return DictionaryOperationResult.Failure("Словарь не найден.");
        }

        var value = dictionary.Values.FirstOrDefault(v => v.Id == valueId);
        if (value is null)
        {
            return DictionaryOperationResult.Failure("Значение не найдено.");
        }

        try
        {
            if (direction < 0)
            {
                dictionary.MoveValueUp(value);
            }
            else
            {
                dictionary.MoveValueDown(value);
            }
        }
        catch (InvalidOperationException ex)
        {
            return DictionaryOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        return DictionaryOperationResult.Success();
    }

    public async Task<DictionaryOperationResult> DeleteValueAsync(
        int dictionaryId, int valueId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var found = await FindValueAsync(dictionaryId, valueId, cancellationToken);
        if (found is null)
        {
            return DictionaryOperationResult.Failure("Значение не найдено.");
        }

        var (dictionary, dictionaryValue) = found.Value;
        var usageCount = await db.ProductParameters.AsNoTracking()
            .CountAsync(p => p.CharacteristicId == valueId, cancellationToken);
        if (usageCount > 0)
        {
            return DictionaryOperationResult.Failure(
                $"Нельзя удалить значение — на него ссылаются параметры {usageCount} товар(ов). Выключите его вместо удаления.");
        }

        var removedValue = dictionaryValue.Value;
        db.DictionaryValues.Remove(dictionaryValue);
        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "DictionaryValueDelete", "Dictionary", dictionaryId.ToString(),
                $"Словарь «{dictionary.Name}»: значение «{removedValue}» удалено"),
            cancellationToken);
        return DictionaryOperationResult.Success();
    }

    private Task<Dictionary?> LoadDictionaryAsync(int dictionaryId, CancellationToken cancellationToken) =>
        db.Dictionaries.Include(d => d.Values).FirstOrDefaultAsync(d => d.Id == dictionaryId, cancellationToken);

    private async Task<(Dictionary Dictionary, DictionaryValue Value)?> FindValueAsync(
        int dictionaryId, int valueId, CancellationToken cancellationToken)
    {
        var dictionary = await LoadDictionaryAsync(dictionaryId, cancellationToken);
        if (dictionary is null)
        {
            return null;
        }

        var value = dictionary.Values.FirstOrDefault(v => v.Id == valueId);
        return value is null ? null : (dictionary, value);
    }
}
