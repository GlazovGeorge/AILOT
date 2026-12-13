using System.Text;
using System.Text.RegularExpressions;
using Ailot.Web.Options;

namespace Ailot.Web.Design;

/// <summary>One editable colour token: form field name, settings key, label and default.</summary>
public sealed record DesignColorField(string Name, string Label, string DefaultValue)
{
    public string Key => "Design:Colors:" + Name;

    public string CssVariable => "--design-" + ToKebab(Name);

    private static string ToKebab(string value)
    {
        var builder = new StringBuilder(value.Length + 6);
        foreach (var symbol in value)
        {
            if (char.IsUpper(symbol) && builder.Length > 0)
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(symbol));
        }

        return builder.ToString();
    }
}

/// <summary>One editable typography role: four tokens per role, key prefix and defaults.</summary>
public sealed record DesignTextStyleField(string Name, string Label, DesignTextStyleOptions Defaults)
{
    public string KeyPrefix => "Design:Typography:" + Name + ":";

    public string CssVariable => "--design-" + Name.ToLowerInvariant();
}

/// <summary>
/// The design-token catalog: defaults, allowed font families, validation and the CSS the site
/// renders. Values live in the <c>Settings</c> table, so saving from the console reloads the
/// configuration and the very next request uses the new theme — no restart.
/// </summary>
public static class DesignTheme
{
    public static readonly IReadOnlyList<DesignColorField> ColorFields =
    [
        new("PageBackground", "Фон страницы", "#f8f9fc"),
        new("Surface", "Фон карточек", "#ffffff"),
        new("Soft", "Мягкий фон (плашки, меню)", "#eff2f8"),
        new("HeaderBackground", "Фон шапки", "#ffffff"),
        new("Text", "Основной текст", "#17233b"),
        new("Muted", "Второстепенный текст", "#5e6b81"),
        new("Border", "Границы и разделители", "#e4e8ef"),
        new("Accent", "Акцент (ссылки, выделения)", "#415cd8"),
        new("PrimaryButtonBackground", "Основная кнопка — фон", "#415cd8"),
        new("PrimaryButtonText", "Основная кнопка — текст", "#ffffff"),
        new("PrimaryButtonHover", "Основная кнопка — наведение", "#344bb9"),
        new("SecondaryButtonBackground", "Вторая кнопка — фон", "#ffffff"),
        new("SecondaryButtonText", "Вторая кнопка — текст", "#17233b"),
        new("SecondaryButtonBorder", "Вторая кнопка — граница", "#e4e8ef"),
    ];

    public static readonly IReadOnlyList<DesignTextStyleField> TextStyleFields =
    [
        new("PageTitle", "Заголовок страницы", new DesignTextStyleOptions
        {
            FontFamily = "Inter",
            FontSize = "68px", FontWeight = "600", LineHeight = "1.1", Color = "#17233b",
        }),
        new("H1", "H1", new DesignTextStyleOptions
        {
            FontFamily = "Inter",
            FontSize = "32px", FontWeight = "600", LineHeight = "1.25", Color = "#17233b",
        }),
        new("H2", "H2", new DesignTextStyleOptions
        {
            FontSize = "26px", FontWeight = "600", LineHeight = "1.25", Color = "#17233b",
        }),
        new("H3", "H3", new DesignTextStyleOptions
        {
            FontSize = "20px", FontWeight = "600", LineHeight = "1.3", Color = "#17233b",
        }),
        new("Body", "Основной текст", new DesignTextStyleOptions
        {
            FontSize = "15px", FontWeight = "400", LineHeight = "1.6", Color = "#17233b",
        }),
        new("Small", "Мелкий текст и подписи", new DesignTextStyleOptions
        {
            FontSize = "13px", FontWeight = "400", LineHeight = "1.5", Color = "#5e6b81",
        }),
        new("Button", "Текст кнопок", new DesignTextStyleOptions
        {
            FontSize = "15px", FontWeight = "600", LineHeight = "1.2", Color = "#ffffff",
        }),
        new("Menu", "Меню и категории", new DesignTextStyleOptions
        {
            FontSize = "13px", FontWeight = "500", LineHeight = "1.4", Color = "#17233b",
        }),
    ];

    /// <summary>Font families a designer may pick; the list is validated on save and on render.</summary>
    public static readonly IReadOnlyList<string> FontFamilies =
    [
        "Segoe UI",
        "system-ui",
        "Arial",
        "Verdana",
        "Tahoma",
        "Georgia",
        "Times New Roman",
        "Trebuchet MS",
        "Cascadia Mono",
        "Courier New",
        "Consolas",
        "Inter",
        "Space Grotesk",
    ];

    public static readonly IReadOnlyList<string> FontWeights = ["300", "400", "500", "600", "700", "800"];

    private static readonly Regex ColorPattern = new("^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$", RegexOptions.Compiled);

    private static readonly Regex SizePattern = new("^(?<value>[1-9][0-9]{0,2})px$", RegexOptions.Compiled);

    private static readonly Regex NumberPattern = new(@"^(?<value>\d{1,2}(?:\.\d{1,2})?)$", RegexOptions.Compiled);

    /// <summary>Current values for the editor: settings key to display value.</summary>
    public static IReadOnlyDictionary<string, string> ReadValues(DesignOptions options)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in ColorFields)
        {
            values[field.Key] = ReadColor(options.Colors, field.Name);
        }

        foreach (var field in TextStyleFields)
        {
            var style = ReadStyle(options.Typography, field.Name);
            values[field.KeyPrefix + "FontFamily"] = style.FontFamily;
            values[field.KeyPrefix + "FontSize"] = style.FontSize;
            values[field.KeyPrefix + "FontWeight"] = style.FontWeight;
            values[field.KeyPrefix + "LineHeight"] = style.LineHeight;
            values[field.KeyPrefix + "Color"] = style.Color;
        }

        return values;
    }

    /// <summary>
    /// Validates one submitted setting. Returns <c>false</c> with a human error when the value is
    /// not a colour, a known font, a pixel size, a weight or a line height.
    /// </summary>
    public static bool TryNormalize(string key, string? rawValue, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        var value = (rawValue ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            error = "Значение не может быть пустым.";
            return false;
        }

        if (ColorFields.Any(field => field.Key == key))
        {
            if (!ColorPattern.IsMatch(value))
            {
                error = "Цвет задаётся как #RGB или #RRGGBB.";
                return false;
            }

            normalized = value.ToLowerInvariant();
            return true;
        }

        var property = key[(key.LastIndexOf(':') + 1)..];
        switch (property)
        {
            case "FontFamily":
                if (!FontFamilies.Contains(value, StringComparer.Ordinal))
                {
                    error = "Шрифт выбирается из списка.";
                    return false;
                }

                normalized = value;
                return true;
            case "FontSize":
                var size = SizePattern.Match(value);
                if (!size.Success || int.Parse(size.Groups["value"].Value) is < 8 or > 120)
                {
                    error = "Размер — целое число от 8 до 120 px.";
                    return false;
                }

                normalized = value.ToLowerInvariant();
                return true;
            case "FontWeight":
                if (!FontWeights.Contains(value))
                {
                    error = "Насыщенность — от 300 до 800.";
                    return false;
                }

                normalized = value;
                return true;
            case "LineHeight":
                var line = NumberPattern.Match(value);
                if (!line.Success || decimal.Parse(line.Groups["value"].Value, System.Globalization.CultureInfo.InvariantCulture) is < 0.8m or > 3m)
                {
                    error = "Межстрочный интервал — число от 0.8 до 3.";
                    return false;
                }

                normalized = value.Replace(',', '.');
                return true;
            case "Color":
                if (!ColorPattern.IsMatch(value))
                {
                    error = "Цвет задаётся как #RGB или #RRGGBB.";
                    return false;
                }

                normalized = value.ToLowerInvariant();
                return true;
            default:
                error = "Неизвестный параметр дизайна.";
                return false;
        }
    }

    /// <summary>
    /// CSS of the current theme: design variables, mappings of the legacy variables and the rules
    /// that apply typography and button colours. Rendered in the head after the main stylesheets,
    /// so a designer's change wins without touching component CSS files.
    /// </summary>
    public static string BuildCss(DesignOptions options)
    {
        var colors = ColorFields.ToDictionary(
            field => field,
            field => CssColor(ReadColor(options.Colors, field.Name), field.DefaultValue));
        var styles = TextStyleFields.ToDictionary(
            field => field,
            field => SanitizeStyle(ReadStyle(options.Typography, field.Name)));

        var css = new StringBuilder();
        css.AppendLine(":root, :root[data-theme=\"light\"] {");
        foreach (var field in ColorFields)
        {
            css.Append("  ").Append(field.CssVariable).Append(": ").Append(colors[field]).AppendLine(";");
        }

        css.AppendLine("  --bg: var(--design-page-background);");
        css.AppendLine("  --surface: var(--design-surface);");
        css.AppendLine("  --surface-2: var(--design-soft);");
        css.AppendLine("  --ink: var(--design-text);");
        css.AppendLine("  --ink-2: var(--design-muted);");
        css.AppendLine("  --line: var(--design-border);");
        css.AppendLine("  --line-strong: color-mix(in srgb, var(--design-border) 72%, var(--design-muted));");
        css.AppendLine("  --accent: var(--design-accent);");
        css.AppendLine("  --accent-ink: var(--design-accent);");
        css.AppendLine("  --btn-bg: var(--design-primary-button-background);");
        css.AppendLine("  --btn-bg-hover: var(--design-primary-button-hover);");
        css.AppendLine("  --btn-fg: var(--design-primary-button-text);");
        css.AppendLine("  --landing-ink: var(--design-text);");
        css.AppendLine("  --landing-muted: var(--design-muted);");
        css.AppendLine("  --landing-line: var(--design-border);");
        css.AppendLine("  --landing-card: var(--design-surface);");
        css.AppendLine("  --landing-soft: var(--design-soft);");
        css.AppendLine("  --landing-accent: var(--design-accent);");
        css.AppendLine("  --landing-accent-2: var(--design-accent);");
        css.AppendLine("  --sys-bg: var(--design-page-background);");
        css.AppendLine("  --sys-surface: var(--design-surface);");
        css.AppendLine("  --sys-surface2: var(--design-soft);");
        css.AppendLine("  --sys-ink: var(--design-text);");
        css.AppendLine("  --sys-muted: var(--design-muted);");
        css.AppendLine("  --sys-line: var(--design-border);");
        css.AppendLine("  --sys-primary: var(--design-accent);");
        css.AppendLine("  --sys-primary2: var(--design-primary-button-hover);");
        css.AppendLine("  --sys-on-primary: var(--design-primary-button-text);");
        css.AppendLine("  --font-text: var(--design-body-family);");
        css.AppendLine("  --font-display: var(--design-h1-family);");
        css.AppendLine("}");

        css.AppendLine(":root {");
        foreach (var field in TextStyleFields)
        {
            var style = styles[field];
            css.Append("  ").Append(field.CssVariable).Append("-family: ").Append(style.FontFamily).AppendLine(";");
            css.Append("  ").Append(field.CssVariable).Append("-size: ").Append(style.FontSize).AppendLine(";");
            css.Append("  ").Append(field.CssVariable).Append("-weight: ").Append(style.FontWeight).AppendLine(";");
            css.Append("  ").Append(field.CssVariable).Append("-line: ").Append(style.LineHeight).AppendLine(";");
            css.Append("  ").Append(field.CssVariable).Append("-color: ").Append(style.Color).AppendLine(";");
        }

        css.AppendLine("}");

        css.AppendLine("""
            body,
            body.landing {
              background: var(--bg);
              color: var(--ink);
              font-family: var(--design-body-family);
              font-size: var(--design-body-size);
              line-height: var(--design-body-line);
            }

            .landing-header,
            .site-header {
              background: var(--header-background, var(--design-header-background));
            }

            .landing-hero h1,
            .sys-hero h1 {
              font-family: var(--design-pagetitle-family);
              font-size: var(--design-pagetitle-size);
              font-weight: var(--design-pagetitle-weight);
              line-height: var(--design-pagetitle-line);
              color: var(--design-pagetitle-color);
            }

            .landing-hero h1 em {
              color: var(--design-accent);
            }

            h1 {
              font-family: var(--design-h1-family);
              font-size: var(--design-h1-size);
              font-weight: var(--design-h1-weight);
              line-height: var(--design-h1-line);
              color: var(--design-h1-color);
            }

            h2,
            .funnel-head,
            .landing-hero-aside h2 {
              font-family: var(--design-h2-family);
              font-size: var(--design-h2-size);
              font-weight: var(--design-h2-weight);
              line-height: var(--design-h2-line);
              color: var(--design-h2-color);
            }

            h3,
            .report-card h3,
            .solution-card h3 {
              font-family: var(--design-h3-family);
              font-size: var(--design-h3-size);
              font-weight: var(--design-h3-weight);
              line-height: var(--design-h3-line);
              color: var(--design-h3-color);
            }

            small,
            .sys-small,
            .funnel-hint,
            .landing-demo-note,
            .landing-route li {
              font-family: var(--design-small-family);
              font-size: var(--design-small-size);
              font-weight: var(--design-small-weight);
              line-height: var(--design-small-line);
              color: var(--design-small-color);
            }

            .landing-btn,
            .sys-btn,
            .btn {
              font-family: var(--design-button-family);
              font-size: var(--design-button-size);
              font-weight: var(--design-button-weight);
              line-height: var(--design-button-line);
            }

            .landing-btn-primary,
            .sys-btn-pri,
            .btn-primary {
              background: var(--btn-bg);
              color: var(--btn-fg);
            }

            .landing-btn-primary:hover,
            .sys-btn-pri:hover,
            .btn-primary:hover {
              background: var(--btn-bg-hover);
            }

            .landing-btn-secondary,
            .sys-btn-ghost,
            .btn-secondary {
              background: var(--secondary-button-background, var(--design-secondary-button-background));
              color: var(--secondary-button-text, var(--design-secondary-button-text));
              border-color: var(--secondary-button-border, var(--design-secondary-button-border));
            }

            .landing-btn-secondary:hover,
            .sys-btn-ghost:hover,
            .btn-secondary:hover {
              border-color: var(--design-accent);
            }

            .landing-categories a,
            .main-nav a {
              font-family: var(--design-menu-family);
              font-size: var(--design-menu-size);
              font-weight: var(--design-menu-weight);
              line-height: var(--design-menu-line);
              color: var(--design-menu-color);
            }

            .landing-btn small,
            .sys-btn small,
            .btn small {
              color: inherit;
              opacity: .85;
            }
            """);
        return css.ToString();
    }

    private static string ReadColor(DesignColorOptions colors, string name) => name switch
    {
        nameof(DesignColorOptions.PageBackground) => colors.PageBackground,
        nameof(DesignColorOptions.Surface) => colors.Surface,
        nameof(DesignColorOptions.Soft) => colors.Soft,
        nameof(DesignColorOptions.HeaderBackground) => colors.HeaderBackground,
        nameof(DesignColorOptions.Text) => colors.Text,
        nameof(DesignColorOptions.Muted) => colors.Muted,
        nameof(DesignColorOptions.Border) => colors.Border,
        nameof(DesignColorOptions.Accent) => colors.Accent,
        nameof(DesignColorOptions.PrimaryButtonBackground) => colors.PrimaryButtonBackground,
        nameof(DesignColorOptions.PrimaryButtonText) => colors.PrimaryButtonText,
        nameof(DesignColorOptions.PrimaryButtonHover) => colors.PrimaryButtonHover,
        nameof(DesignColorOptions.SecondaryButtonBackground) => colors.SecondaryButtonBackground,
        nameof(DesignColorOptions.SecondaryButtonText) => colors.SecondaryButtonText,
        nameof(DesignColorOptions.SecondaryButtonBorder) => colors.SecondaryButtonBorder,
        _ => "#000000",
    };

    private static DesignTextStyleOptions ReadStyle(DesignTypographyOptions typography, string name) => name switch
    {
        "PageTitle" => typography.PageTitle,
        "H1" => typography.H1,
        "H2" => typography.H2,
        "H3" => typography.H3,
        "Body" => typography.Body,
        "Small" => typography.Small,
        "Button" => typography.Button,
        "Menu" => typography.Menu,
        _ => new DesignTextStyleOptions(),
    };

    private static string CssColor(string? value, string fallback) =>
        !string.IsNullOrWhiteSpace(value) && ColorPattern.IsMatch(value.Trim()) ? value.Trim().ToLowerInvariant() : fallback;

    /// <summary>Sanitized style: any invalid value falls back to the field default.</summary>
    private static DesignTextStyleOptions SanitizeStyle(DesignTextStyleOptions style)
    {
        var defaults = new DesignTextStyleOptions();
        return new DesignTextStyleOptions
        {
            FontFamily = FontFamilies.Contains(style.FontFamily) ? style.FontFamily : defaults.FontFamily,
            FontSize = SizePattern.IsMatch(style.FontSize) ? style.FontSize : defaults.FontSize,
            FontWeight = FontWeights.Contains(style.FontWeight) ? style.FontWeight : defaults.FontWeight,
            LineHeight = NumberPattern.IsMatch(style.LineHeight) ? style.LineHeight : defaults.LineHeight,
            Color = CssColor(style.Color, defaults.Color),
        };
    }
}
