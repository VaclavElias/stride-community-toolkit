using Stride.CommunityToolkit.Scripts;
using Stride.Engine;
using Stride.Engine.Processors;

namespace Stride.CommunityToolkit.Engine;

/// <summary>
/// Fits a rectangle centred on the entity's orthographic camera to the main game window.
/// Add this script to the camera in Game Studio or use <see cref="CameraSetup.FitTo"/>.
/// </summary>
/// <remarks>
/// A custom camera aspect ratio takes precedence over the window. With a <see cref="Basic2DCameraController"/>,
/// resizing preserves pan and zoom relative to the fit. H returns to the starting position and latest fit.
/// The script waits while the camera is missing or uses perspective projection.
/// </remarks>
[DataContract(nameof(OrthographicCameraFit))]
[Display("Orthographic Camera Fit")]
[ComponentCategory("Camera")]
public sealed class OrthographicCameraFit : SyncScript
{
    private CameraComponent? _camera;
    private Basic2DCameraController? _controller;

    /// <summary>Creates a fit that runs before the default camera controller.</summary>
    public OrthographicCameraFit() => Priority = -1;

    /// <summary>
    /// The rectangle's width and height in world units along the camera's axes. Changing either
    /// dimension fits the new rectangle in full on the next update.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is non-positive or non-finite.</exception>
    public Vector2 WorldSize
    {
        get;
        set
        {
            ValidateSize(value);
            if (field.X == value.X && field.Y == value.Y) return;

            field = value;
            FittedHeight = null;
        }
    } = new(16f, 10f);

    /// <summary>
    /// Whether the camera follows window changes. Disabling leaves the current view in place
    /// and restores the configured wheel limits. H still returns to the last fitted height after
    /// disabling or removing the script. Re-enabling fits the full rectangle.
    /// </summary>
    public bool Enabled
    {
        get;
        set
        {
            field = value;
            if (!value) FittedHeight = null;
        }
    } = true;

    internal float? FittedHeight { get; private set; }

    internal static void ValidateSize(Vector2 worldSize)
    {
        if (!float.IsFinite(worldSize.X) || !float.IsFinite(worldSize.Y) || worldSize.X <= 0f || worldSize.Y <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(worldSize), worldSize, "Both dimensions must be finite and greater than zero.");
        }
    }

    /// <inheritdoc/>
    public override void Update()
    {
        if (!Enabled) return;

        var buffer = Game.GraphicsDevice.Presenter.BackBuffer;
        Resize(new Int2(buffer.Width, buffer.Height));
    }

    /// <inheritdoc/>
    public override void Cancel()
    {
        ClearFit();
        base.Cancel();
    }

    private void ClearFit()
    {
        _camera = null;
        _controller = null;
        FittedHeight = null;
    }

    internal void Resize(Int2 size)
    {
        if (!Enabled || size.X <= 0 || size.Y <= 0) return;

        if (_camera?.Entity != Entity)
        {
            ClearFit();
            _camera = Entity.Get<CameraComponent>();
        }

        if (_camera is not { Projection: CameraProjectionMode.Orthographic } camera)
        {
            ClearFit();
            return;
        }

        var aspect = camera.UseCustomAspectRatio ? camera.AspectRatio : (float)size.X / size.Y;
        if (aspect <= 0f || !float.IsFinite(aspect)) return;

        var height = CameraMath.FitHeight(WorldSize, aspect);
        if (!float.IsFinite(height)) return;

        // A controller can be added or removed without a resize. A new one needs its own initial fit.
        var controller = Entity.Get<Basic2DCameraController>();
        var previous = controller == _controller ? FittedHeight : null;
        if (height == previous) return;

        _controller = controller;
        FittedHeight = height;

        if (controller is null)
            camera.OrthographicSize = height;
        else
            controller.SetFittedZoom(camera, height, previous);
    }
}