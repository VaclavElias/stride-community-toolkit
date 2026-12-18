using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>One shared instrument deck with a pair of plots, three dials and the system reserves.</summary>
public sealed class DeckWidget(ShipState ship) : HudWidget
{
    private readonly TraceWidget _trace = new();
    private readonly SpectrumWidget _spectrum = new(ship);
    private readonly GaugesWidget _gauges = new(ship);
    private readonly SystemsWidget _systems = new(ship);

    public override void Draw(HudCanvas canvas, HudRect bounds)
    {
        var deck = canvas.Panel(bounds, "deck");
        var plots = deck.TakeLeft(4f);
        var dials = deck.DropLeft(4.3f).TakeLeft(7f);
        var systems = deck.DropLeft(11.6f);

        foreach (var x in (ReadOnlySpan<float>)[plots.Right + 0.15f, dials.Right + 0.15f])
        {
            canvas.Style(1f, 0f);
            canvas.Line(new Vector2(x, deck.Top), new Vector2(x, deck.Bottom), 1f, canvas.Theme.Dim(HudRole.Frame));
        }

        _trace.Draw(canvas, plots.Row(0, 2, 0.26f));
        _spectrum.Draw(canvas, plots.Row(1, 2, 0.26f));
        _gauges.Draw(canvas, dials);
        _systems.Draw(canvas, systems);
    }
}