using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>Projects an original ship design from keel, wing and engine profiles onto the instrument glass.</summary>
internal static class ShipDiagram
{
    // Longitudinal hull stations, from the nose (-X) to the exhaust. Y is up and Z runs across the wings.
    private static readonly Vector3[] Hull =
    [
        new(-1f, 0f, 0.02f), new(-0.59f, 0.1f, 0.13f), new(-0.21f, 0.14f, 0.18f),
        new(0.18f, 0.145f, 0.21f), new(0.56f, 0.13f, 0.19f), new(0.85f, 0.09f, 0.15f),
    ];

    internal static void Draw(HudCanvas canvas, Vector2 center, float scale, ShipClass type, Color colour, bool miniature = false)
    {
        var angle = miniature ? 0.12f : 0.41f + 0.12f * MathF.Sin(canvas.DecorationTime * 0.56f);
        var (sin, cos) = MathF.SinCos(angle);
        var axisX = new Vector2(cos, sin * 0.54f) * scale;
        var axisY = new Vector2(0f, 0.67f) * scale;
        var axisZ = new Vector2(sin, -cos * 0.54f) * scale;
        var span = type switch { ShipClass.Fighter => 1.04f, ShipClass.Interceptor => 0.6f, ShipClass.Freighter => 0.48f, _ => 0.79f };
        var root = type == ShipClass.Interceptor ? -0.72f : -0.32f;
        var tip = type == ShipClass.Fighter ? 0.28f : 0.77f;
        var dim = colour.WithAlpha(0.52f);
        canvas.Style(1f, 0f);

        // Draw the far wing first. Both the inset and the silhouette use the same projection.
        for (var side = -1; side <= 1; side += 2)
        {
            var across = axisZ * side;
            var edge = center + axisX * tip + across * span;
            var leading = center + axisX * root + across * 0.12f;
            var tail = center + axisX * 0.69f + across * 0.15f;
            var outer = edge - axisX * 0.21f;

            ReadOnlySpan<Vector2> wing = [leading, outer, edge, tail];
            canvas.Shapes.DrawPixelPolyline(wing, 1.25f, colour, closed: true);
            if (miniature) continue;

            canvas.Line(leading + axisX * 0.22f, edge, 1f, dim);
            canvas.Line(tail, outer, 1f, dim);
            var fin = center + axisX * 0.75f + across * 0.22f + axisY * 0.37f;
            ReadOnlySpan<Vector2> stabiliser = [tail, fin, fin - axisX * 0.16f, tail - axisX * 0.51f];
            canvas.Shapes.DrawPixelPolyline(stabiliser, 1f, colour);

            // Twin engine nacelles and a bright exhaust lip.
            var engine = center + across * 0.32f;
            var top = engine + axisY * 0.09f;
            var bottom = engine - axisY * 0.08f;
            ReadOnlySpan<Vector2> nacelle = [engine - axisX * 0.09f, top + axisX * 0.18f, top + axisX * 0.89f,
                bottom + axisX * 0.89f, bottom + axisX * 0.18f];
            canvas.Shapes.DrawPixelPolyline(nacelle, 1f, colour, closed: true);
            for (var i = 0; i < 4; i++)
            {
                var offset = axisX * (0.65f + 0.08f * i);
                canvas.Line(top + offset, bottom + offset, i == 3 ? 2f : 1f, colour);
            }
        }

        var nose = center - axisX;
        if (miniature)
        {
            canvas.Line(nose, center + axisX * 0.87f, 2f, colour);
            return;
        }

        var previous = nose;
        var previousTop = nose;
        var previousBottom = nose;
        var previousFar = nose;
        foreach (var station in Hull)
        {
            var position = center + axisX * station.X;
            var width = station.Z * (type == ShipClass.Freighter ? 1.65f : 1f);
            var top = position + axisY * station.Y;
            var bottom = position - axisY * station.Y;
            var near = position + axisZ * width;
            var far = position - axisZ * width;

            canvas.Line(previous, near, 1.3f, colour);
            canvas.Line(previousTop, top, 1.2f, colour);
            canvas.Line(previousBottom, bottom, 1f, dim);
            canvas.Line(previousFar, far, 1f, colour);
            canvas.Line(top, near, 1f, dim);
            canvas.Line(top, far, 1f, dim);
            canvas.Line(bottom, near, 1f, dim);

            previous = near;
            previousTop = top;
            previousBottom = bottom;
            previousFar = far;
        }

        var bridge = center - axisX * 0.16f + axisY * 0.25f;
        ReadOnlySpan<Vector2> canopy = [center - axisX * 0.59f + axisY * 0.1f, bridge, bridge + axisX * 0.24f,
            center + axisX * 0.23f + axisY * 0.14f];
        canvas.Shapes.DrawPixelPolyline(canopy, 1.4f, colour, closed: true);
    }
}