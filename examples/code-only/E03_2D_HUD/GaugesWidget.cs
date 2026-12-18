using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// Three ring gauges in a row: power, temperature and thrust. Each is a dim track, a bright arc
/// that grows clockwise from the top, a tick ring and the figure in the middle. Temperature turns
/// amber when it runs hot.
/// </summary>
public sealed class GaugesWidget(ShipState ship) : HudWidget
{
    private const string Name = "gauges";
    private const float Band = 0.2f;
    private const float Hot = 0.8f;

    public override void Draw(HudCanvas canvas, HudRect bounds)
    {
        var content = !canvas.Skin.Compact ? canvas.Panel(bounds, Name) : bounds;
        var systems = ship.Systems;
        var colour = canvas.Theme.For(HudRole.Engaged);

        DrawRing(canvas, content.Column(0, 3), 0, "POWER", systems.Power, colour);
        DrawRing(canvas, content.Column(1, 3), 1, canvas.Skin.Compact ? "TEMP" : "TEMPERATURE", systems.Temperature, systems.Temperature > Hot ? HudTheme.Caution : colour);
        DrawRing(canvas, content.Column(2, 3), 2, "THRUST", systems.Thrust, colour);
    }

    private static void DrawRing(HudCanvas canvas, HudRect bounds, int index, string caption, float value, Color colour)
    {
        var theme = canvas.Theme;
        var dim = theme.Dim(HudRole.Engaged);
        if (canvas.Skin.Compact)
        {
            DrawDial(canvas, bounds, index, caption, value, colour);
            return;
        }

        var radius = bounds.Height / 2f - 0.2f;
        var center = new Vector2(bounds.Left + radius + 0.3f, bounds.Center.Y);

        value = MathUtil.Clamp(value, 0f, 1f);

        // Track
        canvas.Style(0f, 0.35f, theme.Ground);
        canvas.Shapes.DrawAnnulus(center, radius, radius - Band, dim);

        // Progress, clockwise from twelve o'clock, its glow adding light to the track
        canvas.Style(new HudStyle(0f, 0.95f, colour) { Glow = 3f, GlowColour = colour, Additive = true });
        canvas.Shapes.DrawSector(center, radius, MathUtil.PiOverTwo, -MathUtil.TwoPi * value, colour, radius - Band);

        canvas.DashedRing(center, radius + 0.16f, 3f, 5f, dim);

        // The figure inside the ring, the caption and a bar of cells beside it
        var right = new HudRect(center.X + radius + 0.35f, bounds.Bottom, bounds.Right - center.X - radius - 0.45f, bounds.Height);

        canvas.Text(new(Name, "value", index), $"{value * 100f:0}%", center, HudText.Figure, theme.Text, colour);
        canvas.Text(new(Name, "caption", index), caption, new Vector2(right.Left, center.Y + 0.35f), HudText.Caption.Left, colour);
        canvas.SegmentedBar(HudRect.Centered(new Vector2(right.Center.X, center.Y - 0.2f), new Vector2(right.Width, 0.24f)), 8, value, colour, dim);
    }

    private static void DrawDial(HudCanvas canvas, HudRect bounds, int index, string caption, float value, Color colour)
    {
        var center = bounds.Center + new Vector2(0f, 0.25f);
        var radius = bounds.Width * 0.45f;
        const int Count = 28;
        var open = canvas.Skin.OpenDials;
        var sweep = open ? 1.5f * MathUtil.Pi : MathUtil.TwoPi;
        var start = open ? MathUtil.Pi + MathUtil.PiOverFour : MathUtil.PiOverTwo;
        var step = sweep / Count;
        var lit = (int)MathF.Round(Count * value);

        canvas.Style(1f, 0f);
        canvas.Shapes.DrawArc(center, radius + 0.045f, start, -sweep, colour.WithAlpha(0.35f));

        for (var i = 0; i < Count; i++)
        {
            var cell = i < lit ? colour : colour.WithAlpha(0.16f);
            canvas.Style(0f, 1f, cell);
            canvas.Shapes.DrawSector(center, radius, start - i * step, -step * 0.82f, cell, radius - 0.19f);
        }

        canvas.Text(new(Name, "value", index), $"{value * 100f:0}%", center, new HudText(HudFont.Mono, open ? 0.54f : 0.46f), canvas.Theme.Text);
        canvas.Text(new(Name, "caption", index), caption, center - new Vector2(0f, 1.42f), HudText.Caption, colour);
    }
}