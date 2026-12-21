using Stride.CommunityToolkit.Engine;
using Stride.CommunityToolkit.Scripts;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Engine.Processors;
using Stride.Games;
using Xunit;

namespace Stride.CommunityToolkit.Tests.Engine;

public class OrthographicCameraFitTests
{
    [Theory]
    [InlineData(2560, 1080, 19f)]
    [InlineData(1920, 1080, 19f)]
    [InlineData(1024, 768, 25.05f)]
    [InlineData(800, 800, 33.4f)]
    [InlineData(600, 800, 44.53333f)]
    public void FitKeepsBothDimensionsVisible(int width, int height, float expected)
    {
        var camera = Camera();
        var fit = Fit(camera, new Vector2(33.4f, 19f));

        fit.Resize(new Int2(width, height));

        Assert.Equal(expected, camera.OrthographicSize, 4);
    }

    [Fact]
    public void FittingReplacesTheFixedSizeOnACopy()
    {
        var setup = CameraSetup.Orthographic(orthographicSize: 42f);
        var fitted = setup.FitTo(new Vector2(16f, 10f)).WithController();

        Assert.Equal(42f, setup.OrthographicSize);
        Assert.Null(fitted.OrthographicSize);
        Assert.Null(setup.FitSize);
        Assert.Equal(new Vector2(16f, 10f), fitted.FitSize);
        Assert.True(fitted.Controller);
        Assert.Equal(setup.WithController().FitTo(new Vector2(16f, 10f)), fitted);
    }

    [Fact]
    public void PerspectiveCamerasCannotBeFitted()
    {
        Assert.Throws<InvalidOperationException>(() => CameraSetup.Perspective().FitTo(Vector2.One));
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(1f, -1f)]
    [InlineData(float.PositiveInfinity, 1f)]
    [InlineData(1f, float.NaN)]
    public void RejectsInvalidDimensions(float width, float height)
    {
        var invalid = new Vector2(width, height);
        var previous = new Vector2(24f, 10f);
        var fit = new OrthographicCameraFit { WorldSize = previous };

        Assert.Throws<ArgumentOutOfRangeException>(() => CameraSetup.Orthographic().FitTo(invalid));
        Assert.Throws<ArgumentOutOfRangeException>(() => fit.WorldSize = invalid);
        Assert.Equal(previous, fit.WorldSize);
    }

    [Fact]
    public void AFixedCourtWithoutAControllerFitsAfterRestoringTheWindow()
    {
        var camera = Camera();
        var fit = Fit(camera, new Vector2(16f, 10f));

        fit.Resize(new Int2(1600, 900));
        Assert.Equal(10f, camera.OrthographicSize);

        fit.Resize(new Int2(0, 900));
        fit.Resize(new Int2(800, 0));
        Assert.Equal(10f, camera.OrthographicSize);

        fit.Resize(new Int2(800, 600));
        Assert.Equal(12f, camera.OrthographicSize);
    }

    [Fact]
    public void ACustomProjectionAspectTakesPrecedenceOverTheWindow()
    {
        var camera = Camera();
        var fit = Fit(camera, new Vector2(16f, 10f));
        var size = new Int2(1600, 900);

        fit.Resize(size);
        camera.UseCustomAspectRatio = true;
        camera.AspectRatio = 1f;
        fit.Resize(size);

        Assert.Equal(16f, camera.OrthographicSize);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ZoomSurvivesOrdinaryFramesAndResetRestoresTheLatestFit(bool smooth)
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        controller.EnableSmoothing = smooth;
        var fit = Fit(camera, new Vector2(16f, 10f));

        fit.Resize(new Int2(1600, 900));
        controller.SetZoom(6f);
        fit.Resize(new Int2(1600, 900));
        Assert.Equal(6f, camera.OrthographicSize);

        fit.Resize(new Int2(1280, 720));
        Assert.Equal(6f, camera.OrthographicSize);

        fit.Resize(new Int2(800, 600));
        if (smooth) controller.ApplySmoothMovement(camera, 0.05f);
        Assert.Equal(7.2f, camera.OrthographicSize, 5);

        controller.SetZoom(9f);
        controller.ResetCameraToDefault(camera);
        if (smooth) controller.ApplySmoothMovement(camera, 0.05f);
        Assert.Equal(12f, camera.OrthographicSize);
    }

    [Theory]
    [InlineData(1920f, 1080f, -1f, 1188f)]
    [InlineData(1920f, 1080f, 1f, 981.8182f)]
    [InlineData(0.04f, 0.04f, 1f, 0.036364f)]
    public void FirstWheelStepStartsAtTheFitEvenOutsideTheConfiguredRange(float width, float height, float wheel, float expected)
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        var fit = Fit(camera, new Vector2(width, height));

        fit.Resize(new Int2(1920, 1080));

        Assert.Equal(expected, controller.StepZoom(camera.OrthographicSize, wheel), 5);
        Assert.Equal(0.1f, controller.MinOrthographicSize);
        Assert.Equal(100f, controller.MaxOrthographicSize);
    }

    [Fact]
    public void ReturningToAWideWindowRestoresTheConfiguredZoomRange()
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        controller.MaxOrthographicSize = 20f;
        var fit = Fit(camera, new Vector2(16f, 10f));

        fit.Resize(new Int2(400, 800));
        Assert.Equal(35.2f, controller.StepZoom(camera.OrthographicSize, -1f));
        fit.Resize(new Int2(1280, 720));
        Assert.Equal(20f, controller.StepZoom(camera.OrthographicSize, -10f));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ZoomBeyondTheMaximumAfterResizeCanOnlyStepBackTowardsTheRange(bool smooth)
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        controller.EnableSmoothing = smooth;
        var fit = Fit(camera, new Vector2(16f, 10f));
        fit.Resize(new Int2(1600, 900));
        controller.SetZoom(controller.MaxOrthographicSize);

        fit.Resize(new Int2(800, 600));
        if (smooth) controller.ApplySmoothMovement(camera, 0.05f);
        Assert.Equal(120f, camera.OrthographicSize);
        Assert.Equal(120f, controller.StepZoom(120f, -1f));

        var first = controller.StepZoom(120f, 1f);
        Assert.Equal(120f / 1.1f, first, 4);
        Assert.Equal(first, controller.StepZoom(first, -1f));
        var second = controller.StepZoom(first, 1f);
        Assert.True(second < 100f);
        Assert.Equal(100f, controller.StepZoom(second, -1f));

        controller.ResetCameraToDefault(camera);
        Assert.Equal(12f, camera.OrthographicSize);
    }

    [Fact]
    public void ZoomBelowTheMinimumAfterResizeCanOnlyStepBackTowardsTheRange()
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        var fit = Fit(camera, new Vector2(16f, 10f));
        fit.Resize(new Int2(800, 600));
        controller.SetZoom(controller.MinOrthographicSize);

        fit.Resize(new Int2(1600, 900));
        var height = camera.OrthographicSize;
        Assert.Equal(0.1f * 10f / 12f, height, 6);
        Assert.Equal(height, controller.StepZoom(height, 1f));

        var first = controller.StepZoom(height, -1f);
        Assert.Equal(height * 1.1f, first, 6);
        Assert.Equal(first, controller.StepZoom(first, 1f));
        var second = controller.StepZoom(first, -1f);
        Assert.True(second > 0.1f);
        Assert.Equal(0.1f, controller.StepZoom(second, 1f));
    }

    [Fact]
    public void ResizeScalesBothEndsOfAnUnfinishedZoomAndPreservesPan()
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        controller.EnableSmoothing = true;
        var fit = Fit(camera, new Vector2(16f, 10f));

        fit.Resize(new Int2(1600, 900));
        controller.SetZoom(6f);
        camera.OrthographicSize = 8f;
        camera.Entity.Transform.Position = new Vector3(3f, 4f, 5f);
        fit.Resize(new Int2(800, 600));

        Assert.Equal(new Vector3(3f, 4f, 5f), camera.Entity.Transform.Position);
        Assert.Equal(9.6f, camera.OrthographicSize, 5);
        controller.ApplySmoothMovement(camera, 0.05f);
        Assert.Equal(8.4f, camera.OrthographicSize, 5);
        controller.ApplySmoothMovement(camera, 1f);
        Assert.Equal(7.2f, camera.OrthographicSize, 5);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void SetZoomRejectsInvalidHeights(float height)
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        Assert.Throws<ArgumentOutOfRangeException>(() => controller.SetZoom(height));
    }

    [Fact]
    public void SetZoomUsesItsOwnOrthographicCameraAndKeepsResetSize()
    {
        var controller = new Basic2DCameraController { DefaultOrthographicSize = 12f };
        Assert.Throws<InvalidOperationException>(() => controller.SetZoom(3f));

        var camera = Camera();
        camera.Entity.Add(controller);
        camera.Projection = CameraProjectionMode.Perspective;
        Assert.Throws<InvalidOperationException>(() => controller.SetZoom(3f));
        camera.Projection = CameraProjectionMode.Orthographic;
        controller.SetZoom(3f);
        controller.ApplySmoothMovement(camera, 0.05f);
        Assert.Equal(3f, camera.OrthographicSize);
        controller.ResetCameraToDefault(camera);
        Assert.Equal(12f, camera.OrthographicSize);
    }

    [Theory]
    [InlineData(1080f, -100f, 2160f, 100f)]
    [InlineData(0.04f, 100f, 0.02f, 0.1f)]
    public void OnlyAnActiveFitExtendsTheWheelRange(float height, float wheel, float extended, float configured)
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        var fit = Fit(camera, new Vector2(height, height));
        var size = new Int2(800, 800);
        fit.Resize(size);
        Assert.Equal(extended, controller.StepZoom(height, wheel));

        fit.Enabled = false;
        fit.Resize(new Int2(400, 800));
        Assert.Equal(height, camera.OrthographicSize);
        Assert.Equal(height, controller.StepZoom(height, wheel));
        Assert.Equal(configured, controller.StepZoom(5f, wheel));

        controller.SetZoom(5f);
        fit.Enabled = true;
        fit.Resize(size);
        Assert.Equal(height, camera.OrthographicSize);
        Assert.Equal(extended, controller.StepZoom(height, wheel));

        camera.Entity.Remove(fit);
        Assert.Equal(height, controller.StepZoom(height, wheel));
        Assert.Equal(configured, controller.StepZoom(5f, wheel));
    }

    [Fact]
    public void ANewWorldSizeFitsInFullEvenWhenTheViewportAndHeightStayTheSame()
    {
        var camera = Camera();
        var controller = camera.Entity.Add2DCameraController();
        var fit = Fit(camera, new Vector2(16f, 10f));
        var size = new Int2(1600, 900);
        fit.Resize(size);
        controller.SetZoom(6f);
        fit.WorldSize = new Vector2(12f, 10f);
        fit.Resize(size);
        Assert.Equal(10f, camera.OrthographicSize);
        fit.WorldSize = new Vector2(48f, 27f);
        fit.Resize(size);
        Assert.Equal(27f, camera.OrthographicSize);
    }

    private static OrthographicCameraFit Fit(CameraComponent camera, Vector2 size)
    {
        var fit = new OrthographicCameraFit { WorldSize = size };
        camera.Entity.Add(fit);
        return fit;
    }

    private static CameraComponent Camera()
    {
        var camera = new CameraComponent { Projection = CameraProjectionMode.Orthographic };
        new Entity().Add(camera);

        return camera;
    }
}

[Collection(GameExtensionsRunTests.Name)]
public class OrthographicCameraFitGameTests
{
    [Fact]
    public void ARecordCopyCannotApplyAFitToAPerspectiveCamera()
    {
        using var game = new Game();
        var setup = CameraSetup.Orthographic().FitTo(Vector2.One) with { Projection = CameraProjectionMode.Perspective };
        var error = Assert.Throws<InvalidOperationException>(() => setup.Apply(game));

        Assert.Contains("FitTo", error.Message);
    }

    [Fact]
    public void FitPrecedesStartAndDefaultPriorityScriptsAndRestartsWithItsEntity()
    {
        using var game = new Game();
        var setup = new SceneSetup2D
        {
            Camera = CameraSetup.Orthographic().FitTo(new Vector2(16f, 10f)) with { OrthographicSize = 42f },
            Ground = null,
        };

        game.Run(setup, start: async scene =>
        {
            // Exercise the real scheduler without drawing in the headless host.
            game.SceneSystem.Visible = false;
            var camera = Assert.IsType<CameraComponent>(scene.GetCamera());
            var buffer = game.GraphicsDevice.Presenter.BackBuffer;
            Assert.Equal(Math.Max(10f, 16f * buffer.Height / buffer.Width), camera.OrthographicSize, 4);

            await game.Script.NextFrame();
            camera.UseCustomAspectRatio = true;
            camera.AspectRatio = 1f;
            await game.Script.NextFrame();
            Assert.Equal(16f, camera.OrthographicSize);

            var fit = Assert.IsType<OrthographicCameraFit>(camera.Entity.Get<OrthographicCameraFit>());
            camera.Entity.Scene = null;
            await game.Script.NextFrame();
            Assert.Null(fit.FittedHeight);
            // A returning entity or script gets its first update on the next script tick.
            camera.Entity.Scene = scene;
            camera.AspectRatio = 0.5f;
            await game.Script.NextFrame();
            Assert.Equal(32f, camera.OrthographicSize);

            camera.Entity.Remove(fit);
            camera.AspectRatio = 1f;
            await game.Script.NextFrame();
            Assert.Equal(32f, camera.OrthographicSize);
            camera.Entity.Add(fit);
            await game.Script.NextFrame();
            Assert.Equal(16f, camera.OrthographicSize);

            game.Exit();
        }, context: new GameContextHeadless());
    }
}