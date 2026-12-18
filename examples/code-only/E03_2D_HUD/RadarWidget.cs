using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// The scope: range rings, a sweep that leaves a fading wedge behind it, and the contacts. Click a
/// contact to make it the target.
/// </summary>
public sealed class RadarWidget(ShipState ship) : HudWidget
{
    private const string Name = "radar";
    private const float Trail = 1.1f;

    public override void Draw(HudCanvas canvas, HudRect bounds)
    {
        var theme = canvas.Theme;
        var content = canvas.Panel(bounds, Name, "RADAR", $"{ShipState.RadarRange:0} KM");
        var colour = theme.For(HudRole.Navigation);
        var dim = theme.Dim(HudRole.Navigation);
        var glow = theme.GlowFor(HudRole.Navigation);
        var center = content.Center;
        var classic = !canvas.Skin.Compact;
        var radius = MathF.Min(content.Width, content.Height) / 2f - (classic ? 0.3f : 0.64f);

        // Ground disc
        canvas.Style(HudCanvas.Thin, 0.5f, theme.Ground);
        canvas.Shapes.DrawSolidCircle(center, radius, colour);

        // Range rings, one dashed shape each, and the cross
        canvas.DashedRing(center, radius * 0.66f, 7f, 6f, dim);
        canvas.DashedRing(center, radius * 0.33f, 7f, 6f, dim);

        canvas.Style(HudCanvas.Thin, 0f);
        canvas.Line(center - new Vector2(radius, 0f), center + new Vector2(radius, 0f), HudCanvas.Thin, dim);
        canvas.Line(center - new Vector2(0f, radius), center + new Vector2(0f, radius), HudCanvas.Thin, dim);

        // Classic keeps its tangent fade. The new scopes fade by angle at every range.
        var sweep = ship.RadarSweep;
        var middle = sweep + Trail / 2f;

        canvas.Style(new HudStyle(0f, 1f, colour.WithAlpha(0.45f))
        {
            GradientTo = colour.WithAlpha(0f),
            Angular = !classic,
            GradientAlong = classic ? new Vector2(-MathF.Sin(middle), MathF.Cos(middle)) : null,
        });
        canvas.Shapes.DrawSector(center, radius - 0.03f, sweep, Trail, colour);

        canvas.Style(new HudStyle(HudCanvas.Thin, 0f) { Glow = 1.5f, GlowColour = glow, Additive = true });
        canvas.Line(center, center + Direction(sweep) * radius, HudCanvas.Thick, colour);

        if (!classic) DrawScale(canvas, center, radius, colour, dim);
        if (ship.DecoyLife > 0f) DrawDecoys(canvas, center, radius);

        for (var i = 0; i < ship.Contacts.Length; i++)
        {
            if (!classic) DrawTrail(canvas, center, radius, i);
            DrawContact(canvas, i, center + Direction(ship.Contacts[i].Angle) * ship.Contacts[i].Distance * radius);
        }

        if (!classic) return;

        // Bezel, and a tick ring outside it that turns slowly: its phase is the whole animation
        canvas.Style(new HudStyle(HudCanvas.Thick, 0f) { Glow = 4f, GlowColour = glow });
        canvas.Shapes.DrawArc(center, radius, 0f, MathUtil.TwoPi, colour);
        canvas.DashedRing(center, radius + 0.22f, 4f, 10f, dim, canvas.DecorationTime * 12f);
    }

    private static void DrawScale(HudCanvas canvas, Vector2 center, float radius, Color colour, Color dim)
    {
        canvas.Style(1f, 0f);
        for (var degrees = 0; degrees < 360; degrees += 5)
        {
            var dir = Direction(MathUtil.DegreesToRadians(90f - degrees));
            var major = degrees % 30 == 0;

            canvas.Line(center + dir * (radius + 0.05f), center + dir * (radius + (major ? 0.21f : 0.12f)),
                major ? 1.6f : 1f, major ? colour : dim);

            if (degrees % 45 == 0)
            {
                canvas.Text(new(Name, "bearing", degrees), $"{degrees:000}", center + dir * (radius + 0.49f), HudText.Small, colour);
            }
        }

        ReadOnlySpan<Vector2> nose = [new(0f, 0.16f), new(-0.11f, -0.1f), new(0.11f, -0.1f)];
        canvas.Style(1f, 1f, canvas.Theme.Text);
        canvas.Shapes.DrawSolidPolygon(nose, center, 0f, canvas.Theme.Text);
    }

    private void DrawTrail(HudCanvas canvas, Vector2 center, float radius, int index)
    {
        var colour = ship.Contacts[index].Hostile ? HudTheme.Warning : canvas.Theme.Text;
        for (var i = 1; i <= 5; i++)
        {
            var time = canvas.Time - 0.24f * i;
            if (time < 0f) break;

            var past = Contact.Track(time, index, ship.Flight.Heading);
            canvas.Style(0f, 0.67f - i * 0.11f, colour);
            canvas.Shapes.DrawSolidCircle(center + past * radius, 0.038f, colour);
        }
    }

    private void DrawDecoys(HudCanvas canvas, Vector2 center, float radius)
    {
        var life = ship.DecoyLife;
        canvas.Style(new HudStyle(0f, life, HudTheme.Caution) { Glow = life * 4f, GlowColour = HudTheme.Caution });
        for (var i = -2; i <= 2; i++)
        {
            var distance = (0.1f + (1f - life) * (0.75f - 0.07f * Math.Abs(i))) * radius;
            canvas.Shapes.DrawSolidCircle(center + Direction(-MathUtil.PiOverTwo + i * 0.35f) * distance, 0.06f, HudTheme.Caution);
        }
    }

    private void DrawContact(HudCanvas canvas, int index, Vector2 position)
    {
        var theme = canvas.Theme;
        var contact = ship.Contacts[index];
        var id = new HudId(Name, Index: index);
        var colour = contact.Hostile ? HudTheme.Warning : theme.Text;
        var hover = canvas.Animate(new(Name, "hover", index), canvas.HoversContact(index) ? 1f : 0f);

        var classic = !canvas.Skin.Compact;
        if (classic)
        {
            canvas.Style(0f, 1f, colour);
            canvas.Shapes.DrawSolidCircle(position, 0.07f + 0.04f * hover, colour);
        }
        else
        {
            var flash = canvas.Quiet ? 0f : contact.ReturnStrength(ship.RadarSweep);
            canvas.Style(new HudStyle(1.5f, 0.35f, colour) { Glow = 6f * flash + 3f * hover, GlowColour = colour, Additive = true });
            var size = 0.13f + hover * 0.05f;
            if (contact.Hostile)
            {
                ReadOnlySpan<Vector2> diamond = [new(0f, size), new(-size, 0f), new(0f, -size), new(size, 0f)];
                canvas.Shapes.DrawSolidPolygon(diamond, position, 0f, colour);
                canvas.Style(0f, 1f, Color.White);
                canvas.Shapes.DrawSolidCircle(position, 0.046f, Color.White);
            }
            else if (contact.Type == "Freighter")
            {
                canvas.Box(position, new Vector2(size * 1.5f), colour);
            }
            else
            {
                ReadOnlySpan<Vector2> marker = [position + new Vector2(-size, -0.07f), position + new Vector2(0f, 0.08f), position + new Vector2(size, -0.07f)];
                canvas.Shapes.DrawPixelPolyline(marker, 2f, colour);
            }
        }

        // A hostile pulses its light out over the scope
        if (classic && contact.Hostile)
        {
            var pulse = 0.5f + 0.5f * MathF.Sin(canvas.DecorationTime * 5f);

            canvas.Style(new HudStyle(HudCanvas.Thin, 0f) { Glow = 4f + 6f * pulse, GlowColour = colour, Additive = true });
            canvas.Shapes.DrawArc(position, 0.18f, 0f, MathUtil.TwoPi, colour);
        }

        // The target wears a bracket
        if (index == ship.TargetIndex)
        {
            var commanded = classic ? theme.For(HudRole.Commanded) : theme.Text;

            canvas.Style(new HudStyle(HudCanvas.Thin, 0f) { Glow = classic ? 3f : 0f, GlowColour = commanded, Additive = true });

            foreach (var side in (ReadOnlySpan<Vector2>)[new(-1f, -1f), new(-1f, 1f), new(1f, -1f), new(1f, 1f)])
            {
                canvas.Bracket(position + side * 0.3f, side * 0.14f, HudCanvas.Thin, commanded);
            }
        }

        canvas.HitDisc(id, position, 0.3f);
    }

    private static Vector2 Direction(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));
}