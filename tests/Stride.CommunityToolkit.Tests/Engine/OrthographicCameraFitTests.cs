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
        var fit = new OrthographicCameraFit(new Vector2(33.4f, 19f));

        fit.Resize(camera, new Int2(width, height));

        Assert.Equal(expected, camera.OrthographicSize, 4);
    }

    [Fact]
    public void FittingReplacesTheFixedSizeOnACopy()
    {
        var setup = CameraSetup.Orthographic(orthographicSize: 42f);
        var fitted = setup.FitTo(new Vector2(16f, 10f)).WithController();

        Assert.Equal(42f, setup.OrthographicSize);
        Assert.Null(fitted.OrthographicSize);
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
        Assert.Throws<ArgumentOutOfRangeException>(() => CameraSetup.Orthographic().FitTo(new Vector2(width, height)));
    }

    [Fact]
    public void AFixedCourtWithoutAControllerFitsAfterRestoringTheWindow()
    {
        var camera = Camera();
        var fit = new OrthographicCameraFit(new Vector2(16f, 10f));

        fit.Resize(camera, new Int2(1600, 900));
        Assert.Equal(10f, camera.OrthographicSize);

        fit.Resize(camera, new Int2(0, 900));
        fit.Resize(camera, new Int2(800, 0));
        Assert.Equal(10f, camera.OrthographicSize);

        fit.Resize(camera, new Int2(800, 600));
        Assert.Equal(12f, camera.OrthographicSize);
    }

    [Fact]
    public void ACustomProjectionAspectTakesPrecedenceOverTheWindow()
    {
        var camera = Camera();
        var fit = new OrthographicCameraFit(new Vector2(16f, 10f));
        var size = new Int2(1600, 900);

        fit.Resize(camera, size);
        camera.UseCustomAspectRatio = true;
        camera.AspectRatio = 1f;
        fit.Resize(camera, size);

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
        var fit = new OrthographicCameraFit(new Vector2(16f, 10f));

        fit.Resize(camera, new Int2(1600, 900));
        controller.SetZoom(camera, 6f);
        fit.Resize(camera, new Int2(1600, 900));
        Assert.Equal(6f, camera.OrthographicSize);

        // A change of pixel size counts even when the aspect stays the same.
        fit.Resize(camera, new Int2(1280, 720));
        Assert.Equal(10f, camera.OrthographicSize);

        fit.Resize(camera, new Int2(800, 600));
        if (smooth) controller.ApplySmoothMovement(camera, 0.05f);
        Assert.Equal(12f, camera.OrthographicSize);

        controller.SetZoom(camera, 9f);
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
        var fit = new OrthographicCameraFit(new Vector2(width, height));

        fit.Resize(camera, new Int2(1920, 1080));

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
        var fit = new OrthographicCameraFit(new Vector2(16f, 10f));

        fit.Resize(camera, new Int2(400, 800));
        Assert.Equal(35.2f, controller.StepZoom(camera.OrthographicSize, -1f));
        fit.Resize(camera, new Int2(1280, 720));
        Assert.Equal(20f, controller.StepZoom(camera.OrthographicSize, -10f));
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
    public void FitPrecedesStartAndDefaultPriorityScriptsAndEndsOnRemoval()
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

            camera.Entity.Scene = null;
            await game.Script.NextFrame();
            camera.Entity.Scene = scene;
            camera.AspectRatio = 0.5f;
            await game.Script.NextFrame();
            Assert.Equal(16f, camera.OrthographicSize);

            game.Exit();
        }, context: new GameContextHeadless());
    }
}