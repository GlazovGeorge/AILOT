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
    public string PageBackground { get; set; } = "#fbfdfb";

    public string Surface { get; set; } = "#ffffff";

    public string Soft { get; set; } = "#f2f8f4";

    public string HeaderBackground { get; set; } = "#ffffff";

    public string Text { get; set; } = "#10211a";

    public string Muted { get; set; } = "#5c6f65";

    public string Border { get; set; } = "#dfe8e2";

    public string Accent { get; set; } = "#0f766e";

    public string PrimaryButtonBackground { get; set; } = "#0f766e";

    public string PrimaryButtonText { get; set; } = "#ffffff";

    public string PrimaryButtonHover { get; set; } = "#0d655e";

    public string SecondaryButtonBackground { get; set; } = "#ffffff";

    public string SecondaryButtonText { get; set; } = "#10211a";

    public string SecondaryButtonBorder { get; set; } = "#dfe8e2";
}

/// <summary>One text role: font family, size, weight, line height and colour.</summary>
public sealed class DesignTextStyleOptions
{
    public string FontFamily { get; set; } = "Inter";

    public string FontSize { get; set; } = "16px";

    public string FontWeight { get; set; } = "400";

    public string LineHeight { get; set; } = "1.5";

    public string Color { get; set; } = "#10211a";
}

/// <summary>Typography per text role, as the console editor exposes it.</summary>
public sealed class DesignTypographyOptions
{
    public DesignTextStyleOptions PageTitle { get; set; } = new()
    {
        FontFamily = "Space Grotesk",
        FontSize = "44px",
        FontWeight = "700",
        LineHeight = "1.2",
        Color = "#10211a",
    };

    public DesignTextStyleOptions H1 { get; set; } = new()
    {
        FontFamily = "Space Grotesk",
        FontSize = "32px",
        FontWeight = "700",
        LineHeight = "1.25",
        Color = "#10211a",
    };

    public DesignTextStyleOptions H2 { get; set; } = new()
    {
        FontSize = "26px",
        FontWeight = "700",
        LineHeight = "1.25",
        Color = "#10211a",
    };

    public DesignTextStyleOptions H3 { get; set; } = new()
    {
        FontSize = "20px",
        FontWeight = "600",
        LineHeight = "1.3",
        Color = "#10211a",
    };

    public DesignTextStyleOptions Body { get; set; } = new()
    {
        FontSize = "16px",
        FontWeight = "400",
        LineHeight = "1.6",
        Color = "#10211a",
    };

    public DesignTextStyleOptions Small { get; set; } = new()
    {
        FontSize = "13px",
        FontWeight = "400",
        LineHeight = "1.5",
        Color = "#5c6f65",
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
        FontSize = "14px",
        FontWeight = "600",
        LineHeight = "1.4",
        Color = "#10211a",
    };
}
