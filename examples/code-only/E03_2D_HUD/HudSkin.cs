namespace E03_2D_HUD;

/// <summary>Panel treatment independent of the instrument layout.</summary>
public enum PanelStyle
{
    Chamfered,
    Tabbed,
    Open,
}

/// <summary>The fixed heights of the two side columns. Comms and modes share the remaining space.</summary>
internal readonly record struct SideHeights(float Radar, float Contacts, float Target, float Wing, float Power);

/// <summary>Groups the layout, instrument styles and launch defaults for a cockpit.</summary>
/// <param name="Key">The name accepted by --skin.</param>
/// <param name="Name">The display name.</param>
/// <param name="SideWidth">Width of each side column.</param>
/// <param name="Gap">Space between instruments.</param>
/// <param name="DeckHeight">Height of the shared lower panel, or zero for individual panels.</param>
/// <param name="Panels">How the instrument panels are framed.</param>
public sealed record HudSkin(string Key, string Name, float SideWidth, float Gap, float DeckHeight, PanelStyle Panels)
{
    /// <summary>Large individual panels on a black background.</summary>
    public static readonly HudSkin Classic = new("classic", "Classic", 8f, Hud.Padding, 0f, PanelStyle.Chamfered)
    {
        Heights = new(7f, 4f, 4.2f, 5.2f, 4.4f),
        LabelScale = 1.18f,
        StartWithScenery = false,
        CalibratedRadar = false,
        WireframeTarget = false,
    };

    /// <summary>Tabbed instruments and a planetary horizon.</summary>
    public static readonly HudSkin Orbital = new("orbital", "Orbital Dawn", 7.35f, 0.26f, 4f, PanelStyle.Tabbed);

    /// <summary>Open dials and wireframe terrain.</summary>
    public static readonly HudSkin Vector = new("vector", "Vector Night", 7.35f, 0.28f, 4.1f, PanelStyle.Open)
    {
        OpenDials = true,
        MonoCaptions = true,
        StartWithTerrain = true,
        InitialScheme = 4,
    };

    /// <summary>The order in which K cycles through the layouts.</summary>
    public static IReadOnlyList<HudSkin> All { get; } = [Classic, Orbital, Vector];

    internal SideHeights Heights { get; init; } = new(7.85f, 4.75f, 5.7f, 4.25f, 4.75f);

    /// <summary>Whether the lower instruments share one deck.</summary>
    public bool Compact => DeckHeight > 0f;

    /// <summary>Whether the radar shows a bearing scale, symbols and contact trails.</summary>
    public bool CalibratedRadar { get; init; } = true;

    /// <summary>Whether the target panel shows a wireframe scan.</summary>
    public bool WireframeTarget { get; init; } = true;

    /// <summary>Whether the dials have a gap at the bottom.</summary>
    public bool OpenDials { get; init; }

    /// <summary>Whether to use a monospaced face for captions.</summary>
    public bool MonoCaptions { get; init; }

    /// <summary>The scale for labels. Large instrument readouts use their own size.</summary>
    public float LabelScale { get; init; } = 1.32f;

    /// <summary>Whether to show scenery at launch.</summary>
    public bool StartWithScenery { get; init; } = true;

    /// <summary>Whether the initial view uses wireframe terrain.</summary>
    public bool StartWithTerrain { get; init; }

    /// <summary>The index of the colour scheme at launch.</summary>
    public int InitialScheme { get; init; }

    /// <summary>Applies the skin's typography to an instrument label.</summary>
    /// <param name="style">The widget's text style.</param>
    /// <returns>The style at the skin's scale.</returns>
    public HudText Type(HudText style) => style.Role != HudTextRole.Readout ? style with
    {
        Font = MonoCaptions && style.Role == HudTextRole.Label && style.Font == HudFont.Bold ? HudFont.Mono : style.Font,
        Height = style.Height * LabelScale,
        Glow = Panels == PanelStyle.Chamfered ? style.Glow : 0f,
    } : style;
}