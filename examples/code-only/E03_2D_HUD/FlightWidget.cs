using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>The open forward view. The glass and the sight share a centre even when the tapes change width.</summary>
public sealed class FlightWidget(ShipState ship, FlightBackground background) : HudWidget
{
    private readonly HeadingTapeWidget _heading = new(ship);
    private readonly SightWidget _sight = new(ship, background);
    private readonly WarningWidget _warning = new(ship);

    public override void Draw(HudCanvas canvas, HudRect bounds)
    {
        var flight = ship.Flight;

        _heading.Draw(canvas, bounds.TakeTop(1.8f));
        _sight.Draw(canvas, bounds);

        DrawScale(canvas, bounds, "speed", "VEL", "M/S", flight.Speed, 10f, 1f);
        DrawScale(canvas, bounds, "altitude", "ALT", "M", flight.Altitude, 50f, -1f);
        _warning.Draw(canvas, new HudRect(bounds.Left, bounds.Bottom + 0.35f, bounds.Width, 0.8f));
    }

    private static void DrawScale(HudCanvas canvas, HudRect bounds, string id, string title, string unit, float value, float step, float inward)
    {
        var theme = canvas.Theme;
        var accent = theme.For(HudRole.Navigation);
        var edge = bounds.Center - new Vector2(inward * (bounds.Width / 2f - 0.22f), 0f);
        var axis = Vector2.UnitX * inward;
        var up = Vector2.UnitY;
        var half = bounds.Height * 0.29f;

        canvas.Style(1f, 0f);
        canvas.Line(edge - up * half, edge + up * half, 1f, accent);
        canvas.Text(new(id, "caption"), title, edge + up * (half + 0.6f) + axis * 0.4f, HudText.Caption, accent);
        canvas.Text(new(id, "unit"), unit, edge - up * (half + 0.5f) + axis * 0.4f, HudText.Small, theme.Text);

        var middle = (int)MathF.Floor(value / step);
        for (var i = -10; i <= 10; i++)
        {
            var tick = middle + i;
            var offset = (tick - value / step) * half / 9f;

            if (tick < 0 || MathF.Abs(offset) > half || MathF.Abs(offset) < 0.5f) continue;

            var position = edge + up * offset;
            var major = tick % 2 == 0;
            var alpha = Math.Clamp((half - MathF.Abs(offset)) * 1.5f, 0f, 1f);
            canvas.Line(position, position + axis * (major ? 0.3f : 0.15f), 1f, accent.WithAlpha(alpha));
            if (major)
            {
                canvas.Text(new(id, "tick", i), $"{tick * step:0}", position + axis * 0.43f,
                    inward > 0f ? HudText.Digits.Left : HudText.Digits.Right, theme.Text.WithAlpha(alpha));
            }
        }

        var center = edge + axis * 0.81f;
        canvas.Style(1.25f, 0.85f, theme.Ground);
        canvas.ChamferedPanel(center, new Vector2(1.85f, 0.75f), 0.17f, accent);
        canvas.Text(new(id, "value"), $"{value:0}", center, new HudText(HudFont.Mono, 0.53f), theme.Text);
    }
}