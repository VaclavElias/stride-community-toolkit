using Stride.CommunityToolkit.Rendering;

namespace E03_2D_HUD;

/// <summary>The three fonts the HUD uses.</summary>
public enum HudFont
{
    Sans,
    Bold,
    Mono,
}

internal enum HudTextRole
{
    Readout,
    Label,
    Digits,
}

/// <summary>
/// How a piece of text is set: font, the height of one line in world units, the anchor and the
/// glow. A label can change style when the skin changes.
/// </summary>
public readonly record struct HudText(HudFont Font, float Height, Anchor Anchor = Anchor.MiddleCenter, float Glow = 0f)
{
    internal HudTextRole Role { get; init; }

    // Small bearings need a plain zero that stays distinct from an eight at 720p.
    internal static readonly HudText Digits = new(HudFont.Bold, 0.29f) { Role = HudTextRole.Digits };

    public static readonly HudText Title = new(HudFont.Bold, 0.27f, Anchor.MiddleLeft) { Role = HudTextRole.Label };

    public static readonly HudText Caption = new(HudFont.Bold, 0.24f) { Role = HudTextRole.Label };

    public static readonly HudText Body = new(HudFont.Sans, 0.27f, Anchor.MiddleLeft) { Role = HudTextRole.Label };

    public static readonly HudText Small = new(HudFont.Mono, 0.25f) { Role = HudTextRole.Label };

    public static readonly HudText Value = new(HudFont.Mono, 0.3f) { Role = HudTextRole.Label };

    /// <summary>A figure that matters: the same as <see cref="Value"/>, with a glow.</summary>
    public static readonly HudText Figure = new(HudFont.Mono, 0.3f, Glow: 3f) { Role = HudTextRole.Label };

    /// <summary>The same style, anchored at its left edge.</summary>
    public HudText Left => this with { Anchor = Anchor.MiddleLeft };

    /// <summary>The same style, anchored at its right edge.</summary>
    public HudText Right => this with { Anchor = Anchor.MiddleRight };
}