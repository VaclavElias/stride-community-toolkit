using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// The three instrument columns share the same simulation.
/// Compact layouts reserve most of the centre for flight and group the lower instruments on a deck.
/// </summary>
public sealed class Hud
{
    public const float Width = 32.4f;
    public const float Height = 18f;
    public const float Padding = 0.4f;

    private const float Tape = 2.6f;

    private readonly HudWidget _root;

    public HudSkin Skin { get; }

    public Hud(ShipState ship, HudSkin skin, FlightBackground background)
    {
        Skin = skin;
        var heights = skin.Heights;
        var gap = skin.Gap;
        var left = new HudColumn(gap,
            new RadarWidget(ship).Sized(heights.Radar),
            new ContactsWidget(ship).Sized(heights.Contacts),
            new CommsWidget(ship));

        var right = new HudColumn(gap,
            new TargetWidget(ship).Sized(heights.Target),
            new WingWidget(ship).Sized(heights.Wing),
            new PowerWidget(ship).Sized(heights.Power),
            new ModesWidget(ship));

        var centre = !skin.Compact ? ClassicCentre(ship, background, gap) : new HudColumn(gap,
            new FlightWidget(ship, background),
            new DeckWidget(ship).Sized(skin.DeckHeight));

        _root = new HudRow(gap, left.Sized(skin.SideWidth), centre, right.Sized(skin.SideWidth));
    }

    private static HudColumn ClassicCentre(ShipState ship, FlightBackground background, float gap)
    {
        var flight = new HudRow(gap,
            new TapeGaugeWidget("speed", "VEL", () => ship.Flight.Speed, range: 300f, inward: 1f).Sized(Tape),
            new SightWidget(ship, background),
            new TapeGaugeWidget("altitude", "ALT M", () => ship.Flight.Altitude, range: 2000f, inward: -1f).Sized(Tape));

        return new HudColumn(gap,
            new HeadingTapeWidget(ship).Sized(1.9f),
            flight.Sized(5.4f),
            new WarningWidget(ship).Sized(0.8f),
            new HudRow(gap, new TraceWidget(), new SpectrumWidget(ship)).Sized(1.9f),
            new GaugesWidget(ship).Sized(2.6f),
            new SystemsWidget(ship));
    }

    /// <summary>Draws the instruments across the whole HUD.</summary>
    public void Draw(HudCanvas canvas) => _root.Draw(canvas, HudRect.Centered(Vector2.Zero, new Vector2(Width, Height)));
}