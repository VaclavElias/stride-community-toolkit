using Stride.CommunityToolkit.Engine;
using Stride.CommunityToolkit.Shapes;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Games;

namespace Stride.CommunityToolkit.GoldScenes.Scenes;

/// <summary>
/// The left column draws in the transparent stage and the right in the UI stage. In both, the
/// three ordered batches below must blend exactly like the single reference batch above.
/// </summary>
internal sealed class ShapeOrderScene : IGoldScene
{
    private Layers _scene = null!;
    private Layers _ui = null!;

    public SceneSetup Setup => new SceneSetup2D
    {
        Camera = CameraSetup.Orthographic().FitTo(new Vector2(16f, 8f)),
        ClearColor = new Color(24, 26, 32),
        Ground = null,
    };

    public void Start(Game game, Scene scene)
    {
        _scene = new Layers(game, afterPostEffects: false);
        _ui = new Layers(game, afterPostEffects: true);
    }

    public void Update(Game game, Scene scene, GameTime time)
    {
        _scene.Draw(-4f);
        _ui.Draw(4f);
    }

    private sealed class Layers(Game game, bool afterPostEffects)
    {
        // Register front first and back last, the opposite of their visual order.
        private readonly ShapeBatch _front = game.AddShapeBatch(order: 10, afterPostEffects: afterPostEffects);
        private readonly ShapeBatch _middle = game.AddShapeBatch(afterPostEffects: afterPostEffects);
        private readonly ShapeBatch _back = game.AddShapeBatch(order: -10, afterPostEffects: afterPostEffects);

        internal void Draw(float x)
        {
            DrawRow(new Vector2(x, 2.25f), _middle, _middle, _middle);
            DrawRow(new Vector2(x, -2.25f), _back, _middle, _front);
        }

        private static void DrawRow(Vector2 centre, ShapeBatch back, ShapeBatch middle, ShapeBatch front)
        {
            back.DrawDisc(centre - Vector2.UnitX * 1.3f, 1.6f, new Color(255, 164, 48, 210));
            middle.DrawDisc(centre, 1.6f, new Color(41, 193, 255, 190));
            front.DrawDisc(centre + Vector2.UnitX * 1.3f, 1.6f, new Color(240, 64, 150, 185));
        }
    }
}