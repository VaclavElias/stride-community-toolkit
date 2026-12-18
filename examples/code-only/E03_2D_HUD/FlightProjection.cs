using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>Perspective projection for a forward view. All bearings and elevations are in degrees.</summary>
/// <param name="Height">Full height of the scenery rectangle in drawing units.</param>
/// <param name="Pitch">Elevation of the nose above the horizon.</param>
public readonly record struct FlightProjection(float Height, float Pitch)
{
    /// <summary>Height of the view at a distance of one unit, also passed to the scenery shader.</summary>
    public const float ViewSpan = 1.55f;

    /// <summary>Clockwise degrees from the nose, wrapped at north.</summary>
    public static float RelativeBearing(float azimuth, float heading) => MathUtil.Mod(azimuth - heading, 360f);

    /// <summary>Vertical offset on the centreline for a visible elevation.</summary>
    public float LadderOffset(float elevation) => Height / ViewSpan * MathF.Tan(MathUtil.DegreesToRadians(elevation - Pitch));

    /// <summary>
    /// Project a direction onto the glass, relative to its centre. Returns false for an edge cue.
    /// The direction for a contact behind the pilot is the shortest turn towards it.
    /// </summary>
    public bool Project(float bearing, float elevation, Vector2 limits, out Vector2 offset)
    {
        var yaw = MathUtil.DegreesToRadians(bearing > 180f ? bearing - 360f : bearing);
        var pitch = MathUtil.DegreesToRadians(Pitch);
        var altitude = MathUtil.DegreesToRadians(elevation);
        var ahead = MathF.Cos(altitude) * MathF.Cos(yaw);
        var up = MathF.Sin(altitude);
        var depth = ahead * MathF.Cos(pitch) + up * MathF.Sin(pitch);

        if (depth > MathUtil.ZeroTolerance)
        {
            offset = new Vector2(MathF.Cos(altitude) * MathF.Sin(yaw), up * MathF.Cos(pitch) - ahead * MathF.Sin(pitch));
            offset *= Height / (ViewSpan * depth);
            if (MathF.Abs(offset.X) <= limits.X && MathF.Abs(offset.Y) <= limits.Y) return true;
        }
        else
        {
            offset = new Vector2(yaw, altitude - pitch);
        }

        var scale = MathF.Max(MathF.Abs(offset.X) / limits.X, MathF.Abs(offset.Y) / limits.Y);
        offset /= scale;
        return false;
    }
}