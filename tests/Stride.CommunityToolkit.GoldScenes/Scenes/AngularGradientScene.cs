using Stride.CommunityToolkit.Engine;
using Stride.CommunityToolkit.Shapes;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Games;

namespace Stride.CommunityToolkit.GoldScenes.Scenes;

/// <summary>Signed gradients across the angle wrap, at a full seam, on round caps and on a tilted plane.</summary>
internal sealed class AngularGradientScene : IGoldScene
{
    private ShapeBatch _shapes = null!;

    public SceneSetup Setup => GoldSetup.Orthographic(10f);

    public void Start(Game game, Scene scene) => _shapes = game.AddShapeBatch();

    public void Update(Game game, Scene scene, GameTime time)
    {
        const float Radius = 1.9f;
        var start = new Color(50, 190, 255);
        var end = new Color(255, 115, 50);
        _shapes.BorderWidth = 0f;
        _shapes.Fill.Set(start, 1f);
        _shapes.Gradient.Color = end;
        _shapes.Gradient.Kind = GradientKind.Angular;

        // Sweeps across +X in opposite directions, then a full turn with its seam at +X.
        _shapes.DrawSector(new Vector2(-5f, 2.3f), Radius, -0.7f, 4.7f, start);
        _shapes.DrawSector(new Vector2(0f, 2.3f), Radius, 0.7f, -4.7f, start);
        _shapes.DrawAnnulus(new Vector2(5f, 2.3f), Radius, 1.05f, start);

        // Both caps should take the colour of their nearer endpoint. A tilted sector fades to transparent.
        _shapes.DrawArc(new Vector2(-5f, -2.3f), 1.55f, 0.2f, -4.7f, start, width: 0.7f);
        _shapes.Gradient.Color = new Color(50, 190, 255, 0);
        var normal = Vector3.Normalize(new Vector3(0.8f, 0.45f, 1f));
        _shapes.DrawSector(new Vector3(0f, -2.3f, 0f), normal, Radius, 0.6f, 5.4f, start);

        // Set returns to a linear gradient on exactly the same kind of shape.
        _shapes.Gradient.Set(end, Vector2.UnitX);
        _shapes.DrawAnnulus(new Vector2(5f, -2.3f), Radius, 1.05f, start);
    }
}