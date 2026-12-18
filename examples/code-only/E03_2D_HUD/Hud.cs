using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// The three instrument columns share the same simulation. Classic wraps them in a lighted frame.
/// Compact layouts reserve most of the centre for flight and group the lower instruments on a deck.
/// </summary>
public sealed class Hud
{
    public const float Width = 32.4f;
    public const float Height = 18f;
    public const float Padding = 0.4f;

    // The frame's corners are cut as much as a panel's
    private const float Cut = HudPanel.Cut;
    private const float Tape = 2.6f;

    private readonly HudWidget _root;
    private readonly FrameLights _lights = new(seed: 2026);

    public HudSkin Skin { get; }

    public Hud(ShipState ship, HudSkin skin, FlightBackground background)
    {
        Skin = skin;
        var classic = !skin.Compact;
        var gap = skin.Gap;
        var left = new HudColumn(gap,
            new RadarWidget(ship).Sized(classic ? 7f : 7.85f),
            new ContactsWidget(ship).Sized(classic ? 4f : 4.75f),
            new CommsWidget(ship));

        var right = new HudColumn(gap,
            new TargetWidget(ship).Sized(classic ? 4.2f : 5.7f),
            new WingWidget(ship).Sized(classic ? 5.2f : 4.25f),
            new PowerWidget(ship).Sized(classic ? 4.4f : 4.75f),
            new ModesWidget(ship));

        var centre = classic ? ClassicCentre(ship, background) : new HudColumn(gap,
            new FlightWidget(ship, background),
            new DeckWidget(ship).Sized(skin.DeckHeight));

        _root = new HudRow(gap, left.Sized(skin.SideWidth), centre, right.Sized(skin.SideWidth));
    }

    private static HudColumn ClassicCentre(ShipState ship, FlightBackground background)
    {
        var flight = new HudRow(Padding,
            new TapeGaugeWidget("speed", "VEL", () => ship.Flight.Speed, range: 300f, inward: 1f).Sized(Tape),
            new SightWidget(ship, background),
            new TapeGaugeWidget("altitude", "ALT M", () => ship.Flight.Altitude, range: 2000f, inward: -1f).Sized(Tape));

        return new HudColumn(Padding,
            new HeadingTapeWidget(ship).Sized(1.9f),
            flight.Sized(5.4f),
            new WarningWidget(ship).Sized(0.8f),
            new HudRow(Padding, new TraceWidget(), new SpectrumWidget(ship)).Sized(1.9f),
            new GaugesWidget(ship).Sized(2.6f),
            new SystemsWidget(ship));
    }

    public void Draw(HudCanvas canvas)
    {
        var frame = HudRect.Centered(Vector2.Zero, new Vector2(Width, Height));

        if (Skin.Compact)
        {
            _root.Draw(canvas, frame);
            return;
        }

        DrawFrame(canvas, frame);

        // In the middle of the band the padding leaves between the frame and the panels
        _lights.Draw(canvas, frame, Padding / 2f);

        _root.Draw(canvas, frame.Inset(Padding));
    }

    /// <summary>
    /// The edge of the canopy glass: an outline with its corners cut at 45 degrees, like the
    /// panels, and each corner drawn again brighter as one stroke with two short arms.
    /// </summary>
    private static void DrawFrame(HudCanvas canvas, HudRect frame)
    {
        const float Arm = 1.2f;

        var theme = canvas.Theme;
        var accent = theme.For(HudRole.Frame);
        var half = frame.Size / 2f;

        ReadOnlySpan<Vector2> outline =
        [
            new(-half.X + Cut, -half.Y), new(half.X - Cut, -half.Y), new(half.X, -half.Y + Cut), new(half.X, half.Y - Cut),
            new(half.X - Cut, half.Y), new(-half.X + Cut, half.Y), new(-half.X, half.Y - Cut), new(-half.X, -half.Y + Cut),
        ];

        canvas.Style(HudCanvas.Thin, 0f);
        canvas.Shapes.DrawPixelPolyline(outline, new Vector3(frame.Center, 0f), Vector3.UnitX, Vector3.UnitY, HudCanvas.Thin, theme.Dim(HudRole.Frame), closed: true);

        canvas.Style(new HudStyle(HudCanvas.Thick, 0f) { Glow = 4f, GlowColour = theme.Glow, Additive = true });

        foreach (var side in (ReadOnlySpan<Vector2>)[new(1f, 1f), new(-1f, 1f), new(-1f, -1f), new(1f, -1f)])
        {
            var corner = frame.Center + side * half;

            // Along the top or bottom edge, down the cut, along the left or right edge
            ReadOnlySpan<Vector2> stroke =
            [
                corner - new Vector2(side.X * (Cut + Arm), 0f),
                corner - new Vector2(side.X * Cut, 0f),
                corner - new Vector2(0f, side.Y * Cut),
                corner - new Vector2(0f, side.Y * (Cut + Arm)),
            ];

            canvas.Shapes.DrawPixelPolyline(stroke, HudCanvas.Thick, accent);
        }
    }
}