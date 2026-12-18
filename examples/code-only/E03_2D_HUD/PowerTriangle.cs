using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>The last rendered power control, in world coordinates. The corners are WEP, SHD and ENG.</summary>
public readonly record struct PowerTriangle(Vector2 Top, Vector2 Left, Vector2 Right)
{
    /// <summary>Return barycentric weights, projecting points outside this equilateral triangle to the nearest edge.</summary>
    public Vector3 Weights(Vector2 point)
    {
        var weapons = (point.Y - Left.Y) / (Top.Y - Left.Y);
        var engines = (point.X - Left.X) / (Right.X - Left.X) - weapons / 2f;
        var shields = 1f - weapons - engines;

        // Orthogonal projection onto an edge shares the negative weight equally between its endpoints.
        if (weapons < 0f && weapons <= engines && weapons <= shields)
        {
            engines = Math.Clamp(engines + weapons / 2f, 0f, 1f);
            return new Vector3(0f, 1f - engines, engines);
        }

        if (engines < 0f && engines <= shields)
        {
            weapons = Math.Clamp(weapons + engines / 2f, 0f, 1f);
            return new Vector3(weapons, 1f - weapons, 0f);
        }

        if (shields < 0f)
        {
            weapons = Math.Clamp(weapons + shields / 2f, 0f, 1f);
            return new Vector3(weapons, 0f, 1f - weapons);
        }

        return new Vector3(weapons, shields, engines);
    }
}