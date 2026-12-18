using Stride.CommunityToolkit.Shapes;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Rendering.Materials.ComputeColors;

namespace E03_2D_HUD;

/// <summary>A procedural forward view. The host supplies a rectangle and attitude in degrees.</summary>
public sealed class FlightBackground
{
    private readonly ComputeFloat4 _view = new();
    private readonly ShapeBatch _batch;
    private readonly ComputeShaderClassColor _sky;
    private readonly ComputeShaderClassColor _terrain;

    public FlightBackground(Game game)
    {
        _sky = new ComputeShaderClassColor { MixinReference = "OrbitalHorizon", CompositionNodes = { ["View"] = _view } };

        _terrain = new ComputeShaderClassColor { MixinReference = "WireTerrain", CompositionNodes = { ["View"] = _view } };
        _batch = game.AddShapeBatch(fill: _sky);
        // The 2D compositor sorts transparent objects back to front, using the batch's bounds.
        _batch.BoundingBox = new BoundingBoxExt { Center = new Vector3(0f, 0f, -1f) };
    }

    /// <summary>Whether the active scenery is the wireframe terrain.</summary>
    public bool Terrain { get; set; }

    /// <summary>Whether to draw the scenery behind the sight.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Submits one textured rectangle, or leaves the batch empty to skip the draw.</summary>
    public void Draw(Vector2 center, Vector2 size, float heading, float pitch, Color tint)
    {
        if (!Enabled) return;

        _view.Value = new Vector4(MathUtil.DegreesToRadians(heading), MathUtil.DegreesToRadians(pitch), size.X / size.Y, FlightProjection.ViewSpan);
        _batch.FillSource = Terrain ? _terrain : _sky;
        _batch.Fill.Set(Terrain ? tint : Color.White, 1f);
        _batch.DrawRectangle(center, size, Color.White);
    }
}