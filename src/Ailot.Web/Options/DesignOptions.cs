namespace Ailot.Web.Options;

/// <summary>
/// Design tokens editable in the console: colors and per-role typography. Stored in the
/// <c>Settings</c> table under the <c>Design:</c> prefix, so a save reloads the configuration and
/// the next request renders the new theme without a restart. Every value has a default here; an
/// unset setting falls back to it.
/// </summary>
public sealed class DesignOptions
{
    public DesignColorOptions Colors { get; set; } = new();

    public DesignTypographyOptions Typography { get; set; } = new();
}

/// <summary>Colour tokens of the public site.</summary>
public sealed class DesignColorOptions
{
    public string PageBackground { get; set; } = "#f8f9fc";

    public string Surface { get; set; } = "#ffffff";

    public string Soft { get; set; } = "#eff2f8";

    public string HeaderBackground { get; set; } = "#ffffff";

    public string Text { get; set; } = "#17233b";

    public string Muted { get; set; } = "#5e6b81";

    public string Border { get; set; } = "#e4e8ef";

    public string Accent { get; set; } = "#415cd8";

    public string PrimaryButtonBackground { get; set; } = "#415cd8";

    public string PrimaryButtonText { get; set; } = "#ffffff";

    public string PrimaryButtonHover { get; set; } = "#344bb9";

    public string SecondaryButtonBackground { get; set; } = "#ffffff";

    public string SecondaryButtonText { get; set; } = "#17233b";

    public string SecondaryButtonBorder { get; set; } = "#e4e8ef";
}

/// <summary>One text role: font family, size, weight, line height and colour.</summary>
public sealed class DesignTextStyleOptions
{
    public string FontFamily { get; set; } = "Inter";

    public string FontSize { get; set; } = "16px";

    public string FontWeight { get; set; } = "400";

    public string LineHeight { get; set; } = "1.5";

    public string Color { get; set; } = "#17233b";
}

/// <summary>Typography per text role, as the console editor exposes it.</summary>
public sealed class DesignTypographyOptions
{
    public DesignTextStyleOptions PageTitle { get; set; } = new()
    {
        FontFamily = "Inter",
        FontSize = "68px",
        FontWeight = "600",
        LineHeight = "1.1",
        Color = "#17233b",
    };

    public DesignTextStyleOptions H1 { get; set; } = new()
    {
        FontFamily = "Inter",
        FontSize = "32px",
        FontWeight = "600",
        LineHeight = "1.25",
        Color = "#17233b",
    };

    public DesignTextStyleOptions H2 { get; set; } = new()
    {
        FontSize = "26px",
        FontWeight = "600",
        LineHeight = "1.25",
        Color = "#17233b",
    };

    public DesignTextStyleOptions H3 { get; set; } = new()
    {
        FontSize = "20px",
        FontWeight = "600",
        LineHeight = "1.3",
        Color = "#17233b",
    };

    public DesignTextStyleOptions Body { get; set; } = new()
    {
        FontSize = "15px",
        FontWeight = "400",
        LineHeight = "1.6",
        Color = "#17233b",
    };

    public DesignTextStyleOptions Small { get; set; } = new()
    {
        FontSize = "13px",
        FontWeight = "400",
        LineHeight = "1.5",
        Color = "#5e6b81",
    };

    public DesignTextStyleOptions Button { get; set; } = new()
    {
        FontSize = "15px",
        FontWeight = "600",
        LineHeight = "1.2",
        Color = "#ffffff",
    };

    public DesignTextStyleOptions Menu { get; set; } = new()
    {
        FontSize = "13px",
        FontWeight = "500",
        LineHeight = "1.4",
        Color = "#17233b",
    };
}
