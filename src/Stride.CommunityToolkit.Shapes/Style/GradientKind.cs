namespace Stride.CommunityToolkit.Shapes;

/// <summary>How the fill colour changes across a shape with a gradient.</summary>
public enum GradientKind
{
    /// <summary>Along <see cref="FillGradient.Direction"/> across the shape's extent.</summary>
    Linear,

    /// <summary>Along the signed sweep of a sector, annulus or filled arc. Other shapes use a linear gradient.</summary>
    Angular,
}