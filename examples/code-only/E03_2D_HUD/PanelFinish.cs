namespace E03_2D_HUD;

/// <summary>The panel textures in shader order. The scheme supplies the colour for each finish.</summary>
public enum PanelFinish
{
    /// <summary>Horizontal scan lines.</summary>
    Lines,

    /// <summary>Five-pixel squares at five opacities.</summary>
    Squares,

    /// <summary>A field of fine dots.</summary>
    Dots,

    /// <summary>A hexagonal mesh.</summary>
    Hexagons,

    /// <summary>Irregular patches of wear concentrated at the panel edges.</summary>
    Rust,
}