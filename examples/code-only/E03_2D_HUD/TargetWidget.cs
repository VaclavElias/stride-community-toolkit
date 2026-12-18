using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// What is known about the target: a turning marker, its callsign and type, range, bearing and
/// closing speed, and its hull and shield. It follows whichever contact is selected.
/// </summary>
public sealed class TargetWidget(ShipState ship) : HudWidget
{
    private const string Name = "target";
    private const float MarkerColumn = 2.5f;

    public override void Draw(HudCanvas canvas, HudRect bounds)
    {
        var theme = canvas.Theme;
        var target = ship.Target;
        var content = canvas.Panel(bounds, Name, "TARGET", target.Hostile ? "HOSTILE" : "FRIENDLY");
        var colour = target.Hostile ? HudTheme.Warning : theme.For(HudRole.Commanded);

        if (canvas.Skin.Compact)
        {
            DrawScan(canvas, content, target, colour);
            return;
        }

        DrawMarker(canvas, content.TakeLeft(MarkerColumn), target, colour);

        var facts = content.DropLeft(MarkerColumn + 0.2f);

        canvas.Text(new(Name, "callsign"), target.Callsign, new Vector2(facts.Left, facts.Top - 0.22f), HudText.Value.Left, theme.Text);
        canvas.Text(new(Name, "type"), target.Type.ToUpperInvariant(), new Vector2(facts.Right, facts.Top - 0.22f), HudText.Caption.Right, colour);

        var rows = facts.DropTop(0.55f);

        DrawFact(canvas, rows.Row(0, 5), 0, "RNG", $"{target.Range:0.00} KM");
        DrawFact(canvas, rows.Row(1, 5), 1, "BRG", $"{MathF.Round(target.Bearing) % 360:000}°");
        DrawFact(canvas, rows.Row(2, 5), 2, "CLS", $"{target.Closing:+0;-0;0} M/S");
        DrawBar(canvas, rows.Row(3, 5), 3, "HULL", target.Hull, colour);
        DrawBar(canvas, rows.Row(4, 5), 4, "SHLD", target.Shield, colour);
    }

    private static void DrawScan(HudCanvas canvas, HudRect content, Contact target, Color colour)
    {
        var heading = content.TakeTop(0.62f);
        canvas.Text(new(Name, "callsign"), target.Callsign, heading.At(0f, 0.5f), new HudText(HudFont.Mono, 0.5f).Left, canvas.Theme.Text);
        canvas.Text(new(Name, "type"), target.Type.ToUpperInvariant(), heading.At(1f, 0.5f), HudText.Caption.Right, colour);

        var scan = content.DropTop(0.78f).TakeTop(2.46f);
        var drawing = scan.TakeLeft(3.84f);
        var facts = scan.DropLeft(4.04f);
        var grid = canvas.Theme.For(HudRole.Frame).WithAlpha(0.12f);
        canvas.Style(1f, 0f);

        for (var i = 0; i <= 10; i++)
        {
            canvas.Line(drawing.At(i / 10f, 0f), drawing.At(i / 10f, 1f), 1f, grid);
        }

        for (var i = 0; i <= 6; i++)
        {
            canvas.Line(drawing.At(0f, i / 6f), drawing.At(1f, i / 6f), 1f, grid);
        }

        ShipDiagram.Draw(canvas, drawing.Center, 1.62f, target.Type, colour);
        DrawFact(canvas, facts.Row(0, 3), 0, "RNG", $"{target.Range:0.00} KM");
        DrawFact(canvas, facts.Row(1, 3), 1, "BRG", $"{MathF.Round(target.Bearing) % 360:000}°");
        DrawFact(canvas, facts.Row(2, 3), 2, "CLS", $"{target.Closing:+0;-0;0} M/S");

        var rows = content.DropTop(3.4f);
        DrawBar(canvas, rows.Row(0, 2), 3, "HULL", target.Hull, colour);
        DrawBar(canvas, rows.Row(1, 2), 4, "SHLD", target.Shield, colour);
    }

    /// <summary>A diamond for a hostile and a ring for anything else, inside a dashed ring that turns.</summary>
    private static void DrawMarker(HudCanvas canvas, HudRect bounds, Contact target, Color colour)
    {
        var center = bounds.Center;
        var radius = MathF.Min(bounds.Width, bounds.Height) / 2f - 0.25f;

        canvas.DashedRing(center, radius, 8f, 6f, colour.WithAlpha(0.6f), canvas.DecorationTime * 14f);

        canvas.Style(new HudStyle(HudCanvas.Thin, 0.2f, colour) { Glow = 4f, GlowColour = colour, Additive = true });

        if (target.Hostile)
        {
            var half = radius * 0.55f;

            ReadOnlySpan<Vector2> diamond = [new(0f, -half), new(half, 0f), new(0f, half), new(-half, 0f)];

            canvas.Shapes.DrawSolidPolygon(diamond, center, canvas.DecorationTime * 0.8f, colour);
        }
        else
        {
            canvas.Shapes.DrawSolidCircle(center, radius * 0.45f, colour);
        }

        canvas.Style(HudCanvas.Thin, 0f);

        foreach (var side in (ReadOnlySpan<Vector2>)[new(-1f, -1f), new(-1f, 1f), new(1f, -1f), new(1f, 1f)])
        {
            canvas.Bracket(center + side * (radius + 0.12f), side * 0.3f, HudCanvas.Thin, colour);
        }
    }

    private static void DrawFact(HudCanvas canvas, HudRect row, int index, string caption, string value)
    {
        var theme = canvas.Theme;

        canvas.Text(new(Name, "caption", index), caption, new Vector2(row.Left, row.Center.Y), HudText.Caption.Left, theme.For(HudRole.Frame));
        canvas.Text(new(Name, "value", index), value, new Vector2(row.Right, row.Center.Y), HudText.Small.Right, theme.Text);
    }

    private static void DrawBar(HudCanvas canvas, HudRect row, int index, string caption, float value, Color colour)
    {
        var theme = canvas.Theme;

        canvas.Text(new(Name, "caption", index), caption, new Vector2(row.Left, row.Center.Y), HudText.Caption.Left, theme.For(HudRole.Frame));
        canvas.SegmentedBar(new HudRect(row.Left + 1.1f, row.Center.Y - 0.12f, row.Width - 1.1f, 0.24f), 16, value, colour, theme.Dim(HudRole.Frame));
    }
}