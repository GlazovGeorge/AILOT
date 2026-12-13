using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Ailot.Web.Design;
using Ailot.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Ailot.Web.Pages.Console.Design;

/// <summary>
/// Console editor of the design tokens: colours of buttons, accents, backgrounds and typography of
/// every text role. Values are saved to the Settings table, which reloads the configuration
/// synchronously, so the public site shows the new theme on the next request. The editor renders a
/// live preview of the home page and applies edits to it immediately.
/// </summary>
[ConsolePermission(ConsolePermissions.DesignView)]
public sealed class IndexModel(
    ISettingsStore settingsStore,
    IConsoleAccess consoleAccess,
    IAuditLog auditLog,
    IOptionsSnapshot<DesignOptions> designOptions) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public bool CanEdit { get; private set; }

    public IReadOnlyDictionary<string, string> Values { get; private set; } =
        new Dictionary<string, string>(StringComparer.Ordinal);

    public IReadOnlyList<DesignColorField> ColorFields => DesignTheme.ColorFields;

    public IReadOnlyList<DesignTextStyleField> TextStyleFields => DesignTheme.TextStyleFields;

    public IReadOnlyList<string> FontFamilies => DesignTheme.FontFamilies;

    public IReadOnlyList<string> FontWeights => DesignTheme.FontWeights;

    /// <summary>Whether the current design was already fixed as the base palette.</summary>
    public bool BaselineExists { get; private set; }

    /// <summary>When the base palette was fixed; shown in the editor.</summary>
    public DateTime? BaselineCapturedAtUtc { get; private set; }

    /// <summary>Base colours for the swatch row (label and value).</summary>
    public IReadOnlyList<(string Label, string Value)> BaselineColorSwatches { get; private set; } = [];

    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>Saved named design sets (full snapshots of the design keys).</summary>
    public IReadOnlyList<DesignPresetView> Presets { get; private set; } = [];

    private const string BaselinePrefix = "Design:Baseline:";
    private const string BaselineCapturedAtKey = "Design:Baseline:CapturedAtUtc";
    private const string PresetsKey = "Design:Presets";
    private const int MaxPresets = 30;

    /// <summary>Preset shown in the editor: id, name, capture time and a few swatches.</summary>
    public sealed record DesignPresetView(string Id, string Name, DateTime CreatedAtUtc, IReadOnlyList<string> Swatches);

    private sealed record StoredPreset(string Id, string Name, DateTime CreatedAtUtc, Dictionary<string, string> Values);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.DesignView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        CanEdit = await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken);
        Values = DesignTheme.ReadValues(designOptions.Value);

        var capturedRaw = await settingsStore.GetAsync(BaselineCapturedAtKey, cancellationToken);
        if (DateTimeOffset.TryParse(capturedRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var captured))
        {
            BaselineExists = true;
            BaselineCapturedAtUtc = captured.UtcDateTime;
        }
        else if (CanEdit)
        {
            // The design that exists when the editor is first opened becomes the base palette:
            // random and warmer/colder experiments never lose it.
            await CaptureBaselineAsync(userId, cancellationToken);
            BaselineExists = true;
            BaselineCapturedAtUtc = DateTime.UtcNow;
        }

        if (BaselineExists)
        {
            var swatches = new List<(string Label, string Value)>();
            foreach (var field in DesignTheme.ColorFields)
            {
                var value = await settingsStore.GetAsync(BaselinePrefix + "Colors:" + field.Name, cancellationToken);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    swatches.Add((field.Label, value));
                }
            }

            BaselineColorSwatches = swatches;
        }

        Presets = (await LoadPresetsAsync(cancellationToken))
            .OrderByDescending(preset => preset.CreatedAtUtc)
            .Select(preset => new DesignPresetView(
                preset.Id,
                preset.Name,
                preset.CreatedAtUtc,
                new[]
                {
                    preset.Values.GetValueOrDefault("Design:Colors:PageBackground", "#f8f9fc"),
                    preset.Values.GetValueOrDefault("Design:Colors:Surface", "#ffffff"),
                    preset.Values.GetValueOrDefault("Design:Colors:Accent", "#415cd8"),
                    preset.Values.GetValueOrDefault("Design:Colors:PrimaryButtonBackground", "#415cd8"),
                    preset.Values.GetValueOrDefault("Design:Colors:PrimaryButtonHover", "#344bb9"),
                }.ToList()))
            .ToList();
    }

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostSavePresetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        var name = (Request.Form["presetName"].ToString() ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            name = "Набор от " + DateTime.UtcNow.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        if (name.Length > 80)
        {
            name = name[..80];
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var submitted = JsonSerializer.Deserialize<Dictionary<string, string>>(Request.Form["presetValues"].ToString() ?? "{}");
            if (submitted is not null)
            {
                foreach (var pair in submitted)
                {
                    if (DesignTheme.TryNormalize(pair.Key, pair.Value, out var normalized, out _))
                    {
                        values[pair.Key] = normalized;
                    }
                }
            }
        }
        catch (JsonException)
        {
            StatusMessage = "Не удалось сохранить набор: данные формы повреждены.";
            return RedirectToPage();
        }

        if (values.Count == 0)
        {
            StatusMessage = "Не удалось сохранить набор: в форме нет значений дизайна.";
            return RedirectToPage();
        }

        var presets = (await LoadPresetsAsync(cancellationToken)).ToList();
        presets.Insert(0, new StoredPreset(Guid.NewGuid().ToString("N"), name, DateTime.UtcNow, values));
        if (presets.Count > MaxPresets)
        {
            presets = presets.Take(MaxPresets).ToList();
        }

        await SavePresetsAsync(presets, userId, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "DesignPresetSave", "Design", null, $"Сохранён набор дизайна «{name}»"),
            cancellationToken);
        StatusMessage = $"Набор «{name}» сохранён.";
        return RedirectToPage();
    }

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostApplyPresetAsync(string id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        var preset = (await LoadPresetsAsync(cancellationToken)).FirstOrDefault(item => item.Id == id);
        if (preset is null)
        {
            StatusMessage = "Набор не найден.";
            return RedirectToPage();
        }

        foreach (var pair in preset.Values)
        {
            if (DesignTheme.TryNormalize(pair.Key, pair.Value, out var normalized, out _))
            {
                await settingsStore.SetAsync(pair.Key, normalized, userId, cancellationToken);
            }
        }

        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "DesignPresetApply", "Design", null, $"Применён набор дизайна «{preset.Name}»"),
            cancellationToken);
        StatusMessage = $"Применён набор «{preset.Name}».";
        return RedirectToPage();
    }

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostDeletePresetAsync(string id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        var presets = (await LoadPresetsAsync(cancellationToken)).Where(preset => preset.Id != id).ToList();
        await SavePresetsAsync(presets, userId, cancellationToken);
        StatusMessage = "Набор удалён.";
        return RedirectToPage();
    }

    private async Task<IReadOnlyList<StoredPreset>> LoadPresetsAsync(CancellationToken cancellationToken)
    {
        var raw = await settingsStore.GetAsync(PresetsKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<StoredPreset>>(raw) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private Task SavePresetsAsync(IReadOnlyList<StoredPreset> presets, string userId, CancellationToken cancellationToken) =>
        settingsStore.SetAsync(PresetsKey, JsonSerializer.Serialize(presets), userId, cancellationToken);

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostCaptureBaselineAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        await CaptureBaselineAsync(userId, cancellationToken);
        StatusMessage = "Текущий дизайн зафиксирован как базовая схема.";
        return RedirectToPage();
    }

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostRestoreBaselineAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        var keys = DesignTheme.ReadValues(designOptions.Value).Keys;
        var restored = 0;
        foreach (var key in keys)
        {
            var value = await settingsStore.GetAsync(BaselinePrefix + key["Design:".Length..], cancellationToken);
            if (!string.IsNullOrWhiteSpace(value))
            {
                await settingsStore.SetAsync(key, value, userId, cancellationToken);
                restored += 1;
            }
        }

        if (restored == 0)
        {
            // No base fixed yet: fall back to the release defaults so the editor never gets stuck.
            foreach (var pair in DesignTheme.ReadValues(new DesignOptions()))
            {
                await settingsStore.SetAsync(pair.Key, pair.Value, userId, cancellationToken);
            }

            await CaptureBaselineAsync(userId, cancellationToken);
        }

        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "DesignBaselineRestore", "Design", null, "Дизайн возвращён к базовой схеме"),
            cancellationToken);
        StatusMessage = "Возвращена базовая схема.";
        return RedirectToPage();
    }

    private async Task CaptureBaselineAsync(string userId, CancellationToken cancellationToken)
    {
        foreach (var pair in DesignTheme.ReadValues(designOptions.Value))
        {
            await settingsStore.SetAsync(BaselinePrefix + pair.Key["Design:".Length..], pair.Value, userId, cancellationToken);
        }

        await settingsStore.SetAsync(BaselineCapturedAtKey, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), userId, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "DesignBaselineCapture", "Design", null, "Текущий дизайн зафиксирован как базовая схема"),
            cancellationToken);
    }

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        var normalized = new Dictionary<string, string>(StringComparer.Ordinal);
        var errors = new List<string>();
        foreach (var field in DesignTheme.ColorFields)
        {
            if (DesignTheme.TryNormalize(field.Key, Request.Form[field.Key], out var value, out var error))
            {
                normalized[field.Key] = value;
            }
            else
            {
                errors.Add($"{field.Label}: {error}");
            }
        }

        foreach (var field in DesignTheme.TextStyleFields)
        {
            foreach (var property in new[] { "FontFamily", "FontSize", "FontWeight", "LineHeight", "Color" })
            {
                var key = field.KeyPrefix + property;
                if (DesignTheme.TryNormalize(key, Request.Form[key], out var value, out var error))
                {
                    normalized[key] = value;
                }
                else
                {
                    errors.Add($"{field.Label} / {property}: {error}");
                }
            }
        }

        if (errors.Count > 0)
        {
            HasAccess = true;
            CanEdit = true;
            Values = SubmittedValues();
            StatusMessage = null;
            ModelState.AddModelError(string.Empty, string.Join(" ", errors));
            return Page();
        }

        foreach (var pair in normalized)
        {
            await settingsStore.SetAsync(pair.Key, pair.Value, userId, cancellationToken);
        }

        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "DesignSave", "Design", null, "Дизайн площадки обновлён"),
            cancellationToken);
        StatusMessage = "Дизайн сохранён — обновите страницу сайта, чтобы увидеть изменения.";
        return RedirectToPage();
    }

    [ConsolePermission(ConsolePermissions.DesignEdit)]
    public async Task<IActionResult> OnPostResetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.DesignEdit, cancellationToken))
        {
            return Forbid();
        }

        var defaults = DesignTheme.ReadValues(new DesignOptions());
        foreach (var pair in defaults)
        {
            await settingsStore.SetAsync(pair.Key, pair.Value, userId, cancellationToken);
        }

        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "DesignReset", "Design", null, "Дизайн площадки сброшен к значениям по умолчанию"),
            cancellationToken);
        StatusMessage = "Дизайн сброшен к значениям по умолчанию.";
        return RedirectToPage();
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    /// <summary>Keeps the submitted values in the form after a validation error.</summary>
    private IReadOnlyDictionary<string, string> SubmittedValues()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in DesignTheme.ColorFields)
        {
            values[field.Key] = Request.Form[field.Key].ToString();
        }

        foreach (var field in DesignTheme.TextStyleFields)
        {
            foreach (var property in new[] { "FontFamily", "FontSize", "FontWeight", "LineHeight", "Color" })
            {
                var key = field.KeyPrefix + property;
                values[key] = Request.Form[key].ToString();
            }
        }

        return values;
    }
}
