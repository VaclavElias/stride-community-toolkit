using Stride.CommunityToolkit.Rendering;
using Stride.CommunityToolkit.Scripts;
using Stride.Engine;
using Stride.Engine.Processors;

namespace Stride.CommunityToolkit.Engine;

/// <summary>
/// The camera of a <see cref="SceneSetup"/>: its projection, where it starts, and whether it gets the camera
/// controller. Choose <see cref="Perspective"/> or <see cref="Orthographic"/> and optionally call <see cref="WithController"/>.
/// </summary>
/// <param name="Projection">Perspective or orthographic.</param>
/// <param name="Position">The initial position.</param>
/// <param name="Rotation">
/// The initial rotation in degrees, packed as <c>X = Yaw</c>, <c>Y = Pitch</c>, <c>Z = Roll</c> - the same convention
/// <see cref="GameExtensions.Add3DCamera"/> uses for its <c>initialRotation</c>, and the order the camera controller's F2 panel prints.
/// </param>
/// <param name="Controller">Whether the camera controller is added, after the camera is aimed, so its reset pose is the aimed one.</param>
/// <param name="HelpPosition">Where the 3D controller's key help goes, or <see langword="null"/> for the overlay's own anchor.</param>
/// <param name="OrthographicSize">The height of the view in world units for an orthographic camera, or <see langword="null"/> for the engine's default of 10.</param>
public sealed record CameraSetup(CameraProjectionMode Projection, Vector3 Position, Vector3 Rotation, bool Controller = false, Anchor? HelpPosition = null, float? OrthographicSize = null)
{
    /// <summary>The entity name, which <see cref="GameExtensions.GetCameraEntity"/> finds it by. Defaults to <see cref="CameraDefaults.MainCameraName"/>.</summary>
    public string Name { get; init; } = CameraDefaults.MainCameraName;

    /// <summary>Whether the 3D controller puts its key help on the overlay at all. Defaults to <see langword="true"/>.</summary>
    public bool ShowHelp { get; init; } = true;

    /// <summary>The rectangle requested by <see cref="FitTo"/>, or <see langword="null"/> for a fixed view.
    /// Change <see cref="OrthographicCameraFit.WorldSize"/> on the camera entity to fit another rectangle at run time.</summary>
    public Vector2? FitSize { get; private init; }

    /// <summary>A perspective camera, at <see cref="CameraDefaults.Initial3DPosition"/> looking at the origin unless told otherwise.</summary>
    /// <param name="position">The initial position, or <see langword="null"/> for <see cref="CameraDefaults.Initial3DPosition"/>.</param>
    /// <param name="rotation">The initial rotation in degrees, <c>X = Yaw</c>, <c>Y = Pitch</c>, <c>Z = Roll</c>, or <see langword="null"/> for <see cref="CameraDefaults.Initial3DRotation"/>.</param>
    public static CameraSetup Perspective(Vector3? position = null, Vector3? rotation = null)
        => new(CameraProjectionMode.Perspective, position ?? CameraDefaults.Initial3DPosition, rotation ?? CameraDefaults.Initial3DRotation);

    /// <summary>An orthographic camera, at <see cref="CameraDefaults.Initial2DPosition"/> looking down Z unless told otherwise.</summary>
    /// <param name="position">The initial position, or <see langword="null"/> for <see cref="CameraDefaults.Initial2DPosition"/>.</param>
    /// <param name="rotation">The initial rotation in degrees, <c>X = Yaw</c>, <c>Y = Pitch</c>, <c>Z = Roll</c>, or <see langword="null"/> for <see cref="CameraDefaults.Initial2DRotation"/>.</param>
    /// <param name="orthographicSize">The height of the view in world units, or <see langword="null"/> for the engine's default of 10.</param>
    public static CameraSetup Orthographic(Vector3? position = null, Vector3? rotation = null, float? orthographicSize = null)
        => new(CameraProjectionMode.Orthographic, position ?? CameraDefaults.Initial2DPosition, rotation ?? CameraDefaults.Initial2DRotation, OrthographicSize: orthographicSize);

    /// <summary>
    /// Fits a rectangle centred on the orthographic camera in the game window, on setup and after each resize.
    /// </summary>
    /// <param name="worldSize">The width and height to keep in view, in world units along the camera's axes.</param>
    /// <returns>A copy of this setup with the fit in place of any fixed <see cref="OrthographicSize"/>.</returns>
    /// <remarks>
    /// The fit takes precedence over <see cref="OrthographicSize"/>, even on a later <c>with</c> copy.
    /// Adds <see cref="OrthographicCameraFit"/> to the camera entity. With a controller, resizing preserves
    /// pan and relative zoom. H restores the starting position and latest fit.
    /// If the fitted height exceeds the maximum, the wheel can zoom out to twice that height.
    /// If it falls below the minimum, the wheel can zoom in to half that height. The configured limits stay unchanged.
    /// </remarks>
    /// <exception cref="InvalidOperationException">This camera uses perspective projection.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Either dimension is non-positive or non-finite.</exception>
    public CameraSetup FitTo(Vector2 worldSize)
    {
        ValidateFitProjection();
        OrthographicCameraFit.ValidateSize(worldSize);

        return this with { FitSize = worldSize, OrthographicSize = null };
    }

    /// <summary>The same camera with the controller: the 3D one for a perspective camera, the 2D one for an orthographic camera.</summary>
    /// <param name="helpPosition">Where the 3D controller's key help goes; <see langword="null"/> leaves the overlay's own anchor.</param>
    /// <param name="showHelp"><see langword="false"/> keeps the 3D controller but puts no key help on the overlay.</param>
    public CameraSetup WithController(Anchor? helpPosition = null, bool showHelp = true) => this with { Controller = true, HelpPosition = helpPosition, ShowHelp = showHelp };

    private void ValidateFitProjection()
    {
        if (Projection != CameraProjectionMode.Orthographic)
        {
            throw new InvalidOperationException("FitTo requires an orthographic camera. Start with CameraSetup.Orthographic().");
        }
    }

    internal Entity Apply(Game game)
    {
        // A record copy can change the projection after FitTo.
        if (FitSize.HasValue) ValidateFitProjection();

        var entity = game.Add3DCamera(Name, Position, Rotation, Projection);

        if (OrthographicSize is { } size)
            entity.Get<CameraComponent>().OrthographicSize = size;

        if (Controller)
        {
            if (Projection == CameraProjectionMode.Orthographic)
                entity.Add2DCameraController();
            else
                entity.Add3DCameraController(HelpPosition, showHelp: ShowHelp);
        }

        if (FitSize is { } worldSize)
        {
            var fit = new OrthographicCameraFit { WorldSize = worldSize };
            entity.Add(fit);

            // The game's start callback can inspect the camera before scripts get their first update.
            var buffer = game.GraphicsDevice.Presenter.BackBuffer;
            fit.Resize(new Int2(buffer.Width, buffer.Height));
        }

        return entity;
    }
}