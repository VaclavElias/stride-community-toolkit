using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// The open glass in the middle: the gun-sight, the pitch ladder sliding behind it and the bracket
/// that follows the target. It has no frame. The sight is projected light, so its glow is additive.
/// </summary>
public sealed class SightWidget(ShipState ship, FlightBackground background) : HudWidget
{
    private const string Name = "sight";
    private const float LabelWidth = 3.35f;
    private const float Arm = 1.4f;
    private const float Gap = 0.9f;

    public override void Draw(HudCanvas canvas, HudRect bounds)
    {
        var classic = !canvas.Skin.Compact;
        var size = classic ? bounds.Size + new Vector2(6f, 2.4f) : bounds.Size;
        var safe = classic ? bounds : bounds.Inset(2.2f, 1.65f);
        var view = new FlightProjection(size.Y, ship.Flight.Pitch);
        background.Draw(bounds.Center, size, ship.Flight.Heading, ship.Flight.Pitch, canvas.Theme.For(HudRole.Navigation));

        var visible = view.Project(ship.Target.Bearing, ship.Target.Elevation, safe.Size / 2f - new Vector2(0.54f), out var offset);
        var target = safe.Center + offset;
        var label = LabelPosition(safe, target);

        DrawPitchLadder(canvas, safe, view, target, label);
        DrawReticle(canvas, safe.Center);
        DrawTarget(canvas, safe.Center, target, label, visible);
    }

    /// <summary>Four arcs of one ring with gaps at the cardinal points, four ticks and a dot.</summary>
    private static void DrawReticle(HudCanvas canvas, Vector2 center)
    {
        var theme = canvas.Theme;
        var glow = theme.GlowFor(HudRole.Navigation);

        canvas.Style(new HudStyle(HudCanvas.Thin, 0f) { Glow = 3f, GlowColour = glow, Additive = true });

        // Four arcs read as a sight; a full ring reads as a target
        for (var i = 0; i < 4; i++)
        {
            canvas.Shapes.DrawArc(center, 0.42f, i * MathUtil.PiOverTwo + 0.25f, MathUtil.PiOverTwo - 0.5f, theme.Text);
        }

        canvas.Style(new HudStyle(0f, 1f, theme.Text) { Glow = 2.5f, GlowColour = glow, Additive = true });
        canvas.Shapes.DrawSolidCircle(center, 0.035f, theme.Text);

        canvas.Style(HudCanvas.Thin, 0f);

        foreach (var direction in (ReadOnlySpan<Vector2>)[Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY])
        {
            canvas.Line(center + direction * 0.5f, center + direction * 0.75f, HudCanvas.Thin, theme.Text);
        }
    }

    /// <summary>
    /// A line every ten degrees, sliding with the ship's pitch. Lines above the horizon are solid
    /// and lines below it dashed, the convention aircraft HUDs share.
    /// </summary>
    private static void DrawPitchLadder(HudCanvas canvas, HudRect bounds, FlightProjection view, Vector2 target, Vector2 label)
    {
        var colour = canvas.Theme.For(HudRole.Navigation);
        var center = bounds.Center;
        var window = bounds.Height / 2f - 0.25f;

        for (var pitch = -90; pitch <= 90; pitch += 10)
        {
            if (MathF.Abs(pitch - view.Pitch) >= 50f) continue;

            var offset = view.LadderOffset(pitch);

            if (pitch == 0 || MathF.Abs(offset) > window || MathF.Abs(offset) < 0.6f) continue;

            var y = center.Y + offset;
            var text = $"{pitch:+0;-0}";

            // Fades out towards the edge of the window rather than popping
            var fade = MathUtil.Clamp((window - MathF.Abs(offset)) / 0.5f, 0f, 1f);

            canvas.Style(new HudStyle(HudCanvas.Thin, 0f) { Dash = pitch > 0 ? 0f : 9f, Gap = 6f, Opacity = fade });
            var blocked = Obstruction(y, target, label);
            DrawArm(canvas, center.X - Gap - Arm, y, blocked, colour);
            DrawArm(canvas, center.X + Gap, y, blocked, colour);

            var left = center.X - Arm - Gap - 0.5f;
            var right = center.X + Arm + Gap + 0.5f;
            if (left + 0.4f < blocked.Left || left - 0.4f > blocked.Right)
            {
                canvas.Text(new(Name, "pitch-left", pitch), text, new Vector2(left, y), HudText.Digits, colour.WithAlpha(fade));
            }

            if (right + 0.4f < blocked.Left || right - 0.4f > blocked.Right)
            {
                canvas.Text(new(Name, "pitch-right", pitch), text, new Vector2(right, y), HudText.Digits, colour.WithAlpha(fade));
            }
        }
    }

    // The label and bracket are 1.05 units apart vertically. At most one can cross a given rung.
    internal static (float Left, float Right) Obstruction(float y, Vector2 target, Vector2 label)
    {
        if (MathF.Abs(y - label.Y) < 0.43f) return (label.X - LabelWidth / 2f - 0.1f, label.X + LabelWidth / 2f + 0.1f);
        if (MathF.Abs(y - target.Y) < 0.55f) return (target.X - 0.55f, target.X + 0.55f);

        return (float.PositiveInfinity, float.PositiveInfinity);
    }

    private static void DrawArm(HudCanvas canvas, float start, float y, (float Left, float Right) blocked, Color colour)
    {
        var end = start + Arm;
        if (start < blocked.Left)
        {
            canvas.Line(new Vector2(start, y), new Vector2(Math.Min(end, blocked.Left), y), HudCanvas.Thin, colour);
        }

        if (end > blocked.Right)
        {
            canvas.Line(new Vector2(Math.Max(start, blocked.Right), y), new Vector2(end, y), HudCanvas.Thin, colour);
        }
    }

    private static Vector2 LabelPosition(HudRect bounds, Vector2 target)
    {
        var side = target.X >= bounds.Center.X ? 1f : -1f;
        var x = Math.Clamp(target.X + side * 1.55f, bounds.Left + LabelWidth / 2f, bounds.Right - LabelWidth / 2f);
        var y = target.Y + (target.Y >= bounds.Center.Y ? 1f : -1f) * 1.05f;

        if (y > bounds.Top - 0.3f || y < bounds.Bottom + 0.3f)
        {
            y = 2f * target.Y - y;
        }

        // Keep the caption clear of the centre even when an edge cue points straight up.
        if (MathF.Abs(y - bounds.Center.Y) < 0.97f && MathF.Abs(x - bounds.Center.X) < 2.65f)
        {
            x = bounds.Center.X + side * 2.65f;
        }

        return new Vector2(x, y);
    }

    private void DrawTarget(HudCanvas canvas, Vector2 center, Vector2 position, Vector2 label, bool visible)
    {
        var target = ship.Target;
        var colour = target.Hostile ? HudTheme.Warning : canvas.Theme.For(HudRole.Commanded);
        var ink = Color.Lerp(colour, Color.White, 0.46f);

        canvas.Style(new HudStyle(1.3f, 0f) { Glow = 2f, GlowColour = colour, Additive = true });
        if (visible)
        {
            var half = MathUtil.Lerp(0.42f + 0.035f * MathF.Sin(canvas.DecorationTime * 4f), 0.34f, ship.LockProgress);

            foreach (var side in (ReadOnlySpan<Vector2>)[new(-1f, -1f), new(-1f, 1f), new(1f, -1f), new(1f, 1f)])
            {
                canvas.Bracket(position + side * half, side * 0.16f, 1.6f, colour);
            }

            ShipDiagram.Draw(canvas, position, 0.29f, target.Class, ink, miniature: true);
        }

        if (ship.LockProgress > 0f)
        {
            canvas.Style(2f, 0f);
            canvas.Shapes.DrawArc(position, 0.38f, MathUtil.PiOverTwo, -MathUtil.TwoPi * ship.LockProgress, ink);
        }

        if (!visible)
        {
            var direction = Vector2.Normalize(position - center);
            var normal = new Vector2(-direction.Y, direction.X);
            ReadOnlySpan<Vector2> arrow = [position - direction * 0.15f - normal * 0.18f, position + direction * 0.2f, position - direction * 0.15f + normal * 0.18f];
            canvas.Shapes.DrawPixelPolyline(arrow, 2.5f, colour);
        }

        var step = Vector2.UnitY * (label.Y > position.Y ? 1f : -1f);

        canvas.Style(1f, 0f);
        canvas.Line(position + step * 0.43f, new Vector2(label.X, label.Y - step.Y * 0.25f), 1f, colour);
        canvas.Style(1f, 0.96f, canvas.Theme.Ground);
        canvas.ChamferedPanel(label, new Vector2(LabelWidth, 0.52f), 0.08f, colour);
        canvas.Text(new(Name, "target"), $"{target.Callsign}  {target.Range:0.0} KM", label, HudText.Small, ink);
    }
}