using Stride.CommunityToolkit.Scripts;
using Stride.Engine;

namespace Stride.CommunityToolkit.Engine;

/// <summary>Tracks the game window for one setup camera. A setup can be used for more than one game.</summary>
internal sealed class OrthographicCameraFit(Vector2 worldSize)
{
    private Int2 _lastSize;
    private float _lastAspect;

    internal void Attach(Game game, CameraComponent camera)
    {
        var scripts = game.GetScriptSystem();

        // Fit before the game's start callback, then before default-priority scripts such as the controller.
        FitWindow();
        scripts.AddTask(WatchWindow, priority: -1);

        async Task WatchWindow()
        {
            while (true)
            {
                await scripts.NextFrame();

                if (camera.Entity?.EntityManager is not { } manager || manager != game.SceneSystem.SceneInstance) return;

                FitWindow();
            }
        }

        void FitWindow()
        {
            var buffer = game.GraphicsDevice.Presenter.BackBuffer;
            Resize(camera, new Int2(buffer.Width, buffer.Height));
        }
    }

    internal void Resize(CameraComponent camera, Int2 size)
    {
        if (size.X <= 0 || size.Y <= 0) return;

        var aspect = camera.UseCustomAspectRatio ? camera.AspectRatio : (float)size.X / size.Y;
        if (size == _lastSize && aspect == _lastAspect) return;
        if (aspect <= 0f || !float.IsFinite(aspect)) return;

        _lastSize = size;
        _lastAspect = aspect;

        var height = CameraMath.FitHeight(worldSize, aspect);

        if (camera.Entity.Get<Basic2DCameraController>() is { } controller)
        {
            controller.SetFittedZoom(camera, height);
        }
        else
        {
            camera.OrthographicSize = height;
        }
    }
}