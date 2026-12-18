using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>A pointer target, its optional click action and the contact it highlights across panels.</summary>
internal readonly record struct HudHit(HudId Id, ShipCommand Command = default, int Contact = -1, IHudDrag? Drag = null);

/// <summary>A control that converts a captured pointer position into a value during input.</summary>
internal interface IHudDrag
{
    void Drag(Vector2 position);
}

/// <summary>Keeps a drag on its original control even when the pointer leaves the hit area.</summary>
internal sealed class HudPointer
{
    private const float DragThreshold = 0.1f;

    private HudHit? _capture;
    private Vector2 _start;
    private bool _dragging;

    internal HudHit? Hovered { get; private set; }

    internal void Cancel()
    {
        _capture = null;
        Hovered = null;
    }

    internal ShipCommand Update(HudHit? hit, bool clicked, bool down, Vector2? position)
    {
        Hovered = hit;
        if (!down || position is null) _capture = null;

        if (clicked && hit is { Drag: not null } control && position is { } start)
        {
            _capture = control;
            _start = start;
            // A plain surface takes effect immediately. A button starts with its click action.
            _dragging = control.Command.Action == ShipAction.None;
        }

        if (_capture is { Drag: { } drag } captured && position is { } point)
        {
            _dragging |= Vector2.DistanceSquared(point, _start) > DragThreshold * DragThreshold;
            if (_dragging)
            {
                Hovered = captured;
                drag.Drag(point);
            }
        }

        if (!down) _capture = null;
        return clicked && hit is { } pressed ? pressed.Command : default;
    }
}