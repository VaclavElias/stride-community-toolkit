using Stride.CommunityToolkit.Engine;
using Stride.CommunityToolkit.Shapes;
using Stride.CommunityToolkit.Tests.Engine;
using Stride.Engine;
using Stride.Games;
using Stride.Rendering;
using Xunit;

namespace Stride.CommunityToolkit.Tests.Rendering;

public class ShapeBatchOrderTests
{
    [Fact]
    public void SignedOrderOverridesTheCompositorOrderWithoutMovingOtherFeatures()
    {
        using var feature = new ShapeBatchFeature();
        using var other = new ShapeBatchFeature();
        var front = Node(feature, int.MaxValue);
        var unrelated = Node(other, int.MinValue);
        var middle = Node(feature, 0);
        var back = Node(feature, int.MinValue);
        var leading = Node(other, int.MaxValue);
        RenderNodeFeatureReference[] nodes = [leading, front, unrelated, middle, back];

        feature.OrderBatches(nodes);

        Assert.Equal([leading, back, unrelated, middle, front], nodes);
    }

    [Fact]
    public void EqualOrdersRetainEachViewsOwnSortIncludingWhenAnotherBatchMovesPast()
    {
        using var feature = new ShapeBatchFeature();
        var first = Node(feature, 0);
        var second = Node(feature, 0);
        var behind = Node(feature, -1);
        RenderNodeFeatureReference[] window = [first, second, behind];
        RenderNodeFeatureReference[] mirror = [second, first, behind];

        feature.OrderBatches(window);
        feature.OrderBatches(mirror);

        Assert.Equal([behind, first, second], window);
        Assert.Equal([behind, second, first], mirror);
    }

    [Fact]
    public void TheOrderAppliesToTheWholeBatchAndSurvivesTheFrameReset()
    {
        using var feature = new ShapeBatchFeature();
        var first = Node(feature, 0);
        var second = Node(feature, 0);
        RenderNodeFeatureReference[] nodes = [first, second];

        var batch = (ShapeBatch)first.RenderObject;
        batch.Order = 2;
        batch.Reset();
        feature.OrderBatches(nodes);

        Assert.Equal([second, first], nodes);
    }

    private static RenderNodeFeatureReference Node(ShapeBatchFeature feature, int order)
        => new(feature, default, new ShapeBatch { Order = order });
}

[Collection(GameExtensionsRunTests.Name)]
public class ShapeBatchOrderGameTests
{
    [Fact]
    public void ScreenGridAndFadeRegisterAboveDefaultBatchesInTheUiStage()
    {
        using var game = new Game();

        game.Run(TestSetups.Bare(), start: async _ =>
        {
            // Let each script register its batches without compiling shaders in the test host.
            game.SceneSystem.Visible = false;
            game.AddGrid(GridSpace.Screen).Visible = false;
            await WaitForRegistration();
            var grid = Assert.Single(Overlays());
            var transition = game.AddScreenFade();
            Assert.Equal(1_000, transition.Order);
            Assert.Equal(2_000, grid.Order);

            transition.Order = 100;
            await WaitForRegistration();
            var fade = Assert.Single(Overlays(), batch => batch != grid);
            Assert.Equal(100, fade.Order);

            var hud = game.AddShapeBatch(default, afterPostEffects: true, order: transition.Order + 10);
            Assert.True(hud.Order > fade.Order);
            transition.Cut(covered: true);
            transition.Order = 120;
            Assert.Equal(120, fade.Order);
            Assert.True(hud.Order < fade.Order);
            Assert.Equal(1f, transition.Covered);

            game.Exit();
        }, context: new GameContextHeadless());

        async Task WaitForRegistration()
        {
            // One frame attaches the new entity, the next runs its startup script.
            await game.Script.NextFrame();
            await game.Script.NextFrame();
        }

        IEnumerable<ShapeBatch> Overlays() => game.SceneSystem.SceneInstance.VisibilityGroups
            .SelectMany(group => group.RenderObjects)
            .OfType<ShapeBatch>()
            .Where(batch => batch.RenderGroup == RenderGroup.Group31);
    }
}