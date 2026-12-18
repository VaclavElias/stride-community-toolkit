namespace E03_2D_HUD;

/// <summary>Frame treatment independent of the instrument layout.</summary>
public enum PanelStyle
{
    Chamfered,
    Tabbed,
    Open,
}

/// <summary>
/// Register a cockpit here. A positive deck height groups the lower instruments into one compact panel.
/// The suggested background and colour apply only at launch. Switching skins keeps the pilot's choices.
/// </summary>
public sealed record HudSkin(string Key, string Name, float SideWidth, float Gap, float DeckHeight, PanelStyle Panels)
{
    public static readonly HudSkin Classic = new("classic", "Classic", 8f, Hud.Padding, 0f, PanelStyle.Chamfered);

    public static readonly HudSkin Orbital = new("orbital", "Orbital Dawn", 7.35f, 0.26f, 4f, PanelStyle.Tabbed);

    public static readonly HudSkin Vector = new("vector", "Vector Night", 7.35f, 0.28f, 4.1f, PanelStyle.Open)
    {
        OpenDials = true,
        MonoCaptions = true,
        StartWithTerrain = true,
        InitialScheme = 4,
    };

    public static IReadOnlyList<HudSkin> All { get; } = [Classic, Orbital, Vector];

    public bool Compact => DeckHeight > 0f;

    public bool OpenDials { get; init; }

    public bool MonoCaptions { get; init; }

    public bool StartWithTerrain { get; init; }

    public int InitialScheme { get; init; }

    /// <summary>Scale the small instrument labels, leaving the custom readouts at their design size.</summary>
    public HudText Type(HudText style)
    {
        if (style.Height > 0.3f) return style;
        if (!Compact) return style with { Height = style.Height * 1.18f };

        return style with
        {
            Font = MonoCaptions && style.Font == HudFont.Bold ? HudFont.Mono : style.Font,
            Height = style.Height * 1.32f,
            Glow = 0f,
        };
    }
}