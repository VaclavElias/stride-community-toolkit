using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>
/// A simulated cockpit shared by the demo pilot and manual controls. It needs no rendering or input services.
/// </summary>
public sealed class ShipState
{
    /// <summary>The radar's range in kilometres.</summary>
    public const float RadarRange = 5f;

    // A new comms line arrives this often, in seconds
    private const float CommsInterval = 2.4f;

    /// <summary>How many decoys the ship carries when full.</summary>
    private const int DecoyLoad = 48;

    private float _reportSeconds;
    private readonly Mode _lock = new(ModeKind.Lock);

    /// <summary>Sets up the four mode buttons in display order.</summary>
    public ShipState()
    {
        Modes = [new(ModeKind.Vtol, available: false), new(ModeKind.Gear) { Engaged = true }, _lock, new(ModeKind.Decoy)];
    }

    public FlightState Flight { get; } = new();

    public SystemsState Systems { get; } = new();

    public PowerState Power { get; } = new();

    public Contact[] Contacts { get; } =
    [
        new("RAIDER-1", ShipClass.Corvette, hostile: true),
        new("BADGER", ShipClass.Fighter, hostile: false),
        new("VIPER", ShipClass.Fighter, hostile: false),
        new("MAKO", ShipClass.Interceptor, hostile: false),
        new("HAULER-7", ShipClass.Freighter, hostile: false),
    ];

    public Wingman[] Wing { get; } =
    [
        new("BADGER", 1f),
        new("VIPER", 0.62f),
        new("MAKO", 0.87f),
        new("KESTREL", 0.3f),
    ];

    public Mode[] Modes { get; }

    public CommsLine[] Comms { get; } =
    [
        new("BADGER", "wait, first fight me"),
        new("VIPER", "I am not waiting ten minutes"),
        new("BADGER", "I am here, outside Grim"),
        new("SYSTEM", "Jump beacon in range", CommsKind.System),
        new("VIPER", "ok, give me a minute"),
        new("MAKO", "copy, holding at the gate"),
        new("RAIDER-1", "you are in our lane", CommsKind.Hostile),
        new("BADGER", "switching ships?"),
        new("VIPER", "we are having a real fight"),
        new("SYSTEM", "Shield cells at half charge", CommsKind.System),
        new("MAKO", "that one is a transport snub"),
        new("RAIDER-1", "last warning", CommsKind.Hostile),
        new("KESTREL", "fuel is low, heading back"),
        new("BADGER", "look at your six"),
    ];

    /// <summary>Which contact is the target.</summary>
    public int TargetIndex
    {
        get;
        set
        {
            if (value == field) return;
            field = value;
            if (_lock.Engaged) ReleaseLock();
        }
    }

    public float LockProgress { get; private set; }

    public float DecoyLife { get; private set; }

    public CommsLine? Report { get; private set; }

    /// <summary>Applies the action picked before the instruments draw, even while paused.</summary>
    internal void Apply(ShipCommand command)
    {
        switch (command.Action)
        {
            case ShipAction.SelectTarget:
                TargetIndex = command.Index;
                break;
            case ShipAction.SelectWing:
                SelectedWing = command.Index;
                break;
            case ShipAction.ActivateMode:
                ActivateMode(command.Index);
                break;
            case ShipAction.FocusPower:
                Power.Focus = command.Index;
                break;
        }
    }

    /// <summary>Switches gear, acquires or releases a contact, or fires one decoy.</summary>
    /// <param name="index">The button in <see cref="Modes"/>.</param>
    public void ActivateMode(int index)
    {
        var mode = Modes[index];
        if (!mode.Available) return;

        switch (mode.Kind)
        {
            case ModeKind.Decoy:
                Decoys--;
                DecoyLife = 1f;
                mode.Available = Decoys > 0;
                Announce("Decoy deployed");
                break;
            case ModeKind.Lock when _lock.Engaged:
                ReleaseLock();
                break;
            case ModeKind.Lock:
                _lock.Engaged = true;
                Announce($"Tracking {Target.Callsign}");
                break;
            default:
                mode.Engaged = !mode.Engaged;
                break;
        }
    }

    private void ReleaseLock()
    {
        _lock.Engaged = false;
        LockProgress = 0f;
        Announce("Lock released");
    }

    private void Announce(string message)
    {
        Report = new CommsLine("SYSTEM", message, CommsKind.System);
        _reportSeconds = 3f;
    }

    public int FindContact(string callsign)
    {
        for (var i = 0; i < Contacts.Length; i++)
        {
            if (Contacts[i].Callsign == callsign) return i;
        }

        return -1;
    }

    public Contact Target => Contacts[TargetIndex];

    /// <summary>Which wingman is selected.</summary>
    public int SelectedWing { get; set; } = 1;

    /// <summary>The angle of the radar's sweep in radians.</summary>
    public float RadarSweep { get; private set; }

    /// <summary>How many comms lines have arrived, with the fraction of the next one's wait.</summary>
    public float CommsPosition { get; private set; }

    public int Decoys { get; private set; } = DecoyLoad;

    public float[] Spectrum { get; } = new float[14];

    /// <summary>The traced signal at a moment in time, from 0 to 1.</summary>
    public static float Signal(float time)
        => MathUtil.Clamp(0.5f + 0.3f * MathF.Sin(time * 4f) + 0.15f * MathF.Sin(time * 13f) + 0.05f * MathF.Sin(time * 41f), 0f, 1f);

    /// <summary>The slower signal drawn behind it, from 0 to 1.</summary>
    public static float Reference(float time)
        => MathUtil.Clamp(0.45f + 0.28f * MathF.Sin(time * 1.7f + 1f) + 0.08f * MathF.Sin(time * 6f), 0f, 1f);

    /// <summary>Moves the ship to a moment in time.</summary>
    /// <param name="time">The ship's clock in seconds.</param>
    /// <param name="elapsed">Simulation seconds since the previous update.</param>
    /// <param name="steering">Yaw right and pitch up, each from -1 to 1.</param>
    public void Advance(float time, float elapsed, Vector2 steering)
    {
        Flight.Advance(time, elapsed, steering);
        Systems.Advance(time, Flight.Speed, Power);

        _reportSeconds -= elapsed;
        if (_reportSeconds <= 0f) Report = null;

        DecoyLife = MathF.Max(0f, DecoyLife - elapsed / 1.6f);
        if (_lock.Engaged && LockProgress < 1f)
        {
            LockProgress = MathF.Min(1f, LockProgress + elapsed * (0.4f + 1.2f * Power.Weapons));
            if (LockProgress == 1f) Announce($"Locked on {Target.Callsign}");
        }

        RadarSweep = -time * 1.4f;
        CommsPosition = time / CommsInterval;

        for (var i = 0; i < Contacts.Length; i++)
        {
            Contacts[i].Advance(time, i, Flight.Heading);
        }

        for (var i = 0; i < Spectrum.Length; i++)
        {
            Spectrum[i] = MathUtil.Clamp(0.45f + 0.4f * MathF.Sin(time * (1.5f + i * 0.3f) + i) + 0.1f * MathF.Sin(time * 9f + i * 3f), 0.02f, 1f);
        }

        Wing[1].Value = 0.5f + 0.5f * MathF.Sin(time * 0.7f);
    }
}

/// <summary>Where the ship is going: the four figures the sight, the tapes and the compass show.</summary>
public sealed class FlightState
{
    private bool _returnPending;
    private float _returnWeight;
    private float _headingOffset;
    private float _pitchOffset;

    public float Speed { get; private set; }

    public float Altitude { get; private set; }

    public float Heading { get; private set; } = 150f;

    public float Pitch { get; private set; }

    /// <summary>In manual flight releasing the controls holds the current attitude.</summary>
    public bool Manual { get; private set; }

    /// <summary>Switches between manual and scripted flight with a smooth handover across north.</summary>
    public void TogglePilot()
    {
        Manual = !Manual;
        _returnPending = !Manual;
    }

    internal void Advance(float time, float elapsed, Vector2 steering)
    {
        Speed = 150f + 90f * MathF.Sin(time * 0.35f) + 15f * MathF.Sin(time * 2.1f);
        Altitude = 1100f + 600f * MathF.Sin(time * 0.21f + 1f);
        if (steering != Vector2.Zero) Manual = true;
        if (Manual)
        {
            Heading = MathUtil.Mod(Heading + steering.X * 42f * elapsed, 360f);
            Pitch = Math.Clamp(Pitch + steering.Y * 30f * elapsed, -80f, 80f);
            return;
        }

        var heading = 150f + 40f * MathF.Sin(time * 0.17f) + 6f * MathF.Sin(time * 0.9f);
        var pitch = 8f * MathF.Sin(time * 0.4f) + 3f * MathF.Sin(time * 1.3f);

        if (_returnPending)
        {
            _returnPending = false;
            _returnWeight = 1f;
            _headingOffset = MathUtil.Mod(Heading - heading + 180f, 360f) - 180f;
            _pitchOffset = Pitch - pitch;
        }

        Heading = MathUtil.Mod(heading + _headingOffset * _returnWeight, 360f);
        Pitch = Math.Clamp(pitch + _pitchOffset * _returnWeight, -80f, 80f);
        _returnWeight = MathUtil.ExpDecay(_returnWeight, 0f, 3f, elapsed);
    }
}

/// <summary>How the ship is doing: the six figures the gauges, the bars and the warning strip show.</summary>
public sealed class SystemsState
{
    public float Hull { get; private set; } = 0.87f;

    public float Shield { get; private set; }

    public float Fuel { get; private set; }

    public float Power { get; private set; }

    public float Temperature { get; private set; }

    public float Thrust { get; private set; }

    internal void Advance(float time, float speed, PowerState power)
    {
        // The shield drains for ten seconds, then recharges over the next ten
        var cycle = time % 20f;

        Shield = cycle < 10f ? 1f - cycle / 10f * 0.9f : 0.1f + (cycle - 10f) / 10f * 0.9f;

        // Shield power offsets a share of the current deficit. Equal power preserves the demo cycle.
        var boost = power.Shields - 1f / 3f;
        Shield = Math.Clamp(Shield + boost * (1f - Shield), 0f, 1f);
        Fuel = 0.9f - time % 240f / 240f * 0.8f;
        Power = 0.55f + 0.35f * MathF.Sin(time * 0.6f);
        Temperature = 0.5f + 0.4f * MathF.Sin(time * 0.25f + 2f);
        Thrust = MathUtil.Clamp(speed / 300f * (0.5f + 1.5f * power.Engines) + 0.1f * MathF.Sin(time * 3f), 0f, 1f);
    }
}

/// <summary>
/// How the reactor's output is shared between weapons, shields and engines. The shares add up to
/// one. Focusing a system gives it the most, and the shares move there over a moment.
/// </summary>
public sealed class PowerState
{
    public const int Custom = -2;
    public const int Balanced = -1;

    private const float FocusedShare = 0.6f;

    public static IReadOnlyList<string> Names { get; } = ["WEP", "SHD", "ENG"];

    /// <summary>The share of each system, in the order of <see cref="Names"/>.</summary>
    public float[] Shares { get; } = [1f / 3f, 1f / 3f, 1f / 3f];

    internal float Weapons => Shares[0];
    internal float Shields => Shares[1];
    internal float Engines => Shares[2];

    /// <summary>The focused system, <see cref="Balanced"/> or <see cref="Custom"/>.</summary>
    public int Focus { get; set; } = Balanced;

    /// <summary>Sets the split directly while dragging. The triangle supplies normalised weights.</summary>
    public void Allocate(Vector3 split)
    {
        Focus = Custom;
        Shares[0] = split.X;
        Shares[1] = split.Y;
        Shares[2] = split.Z;
    }

    /// <summary>Rounds cumulative shares so the three displayed percentages always add up to 100.</summary>
    public int Percent(int index)
    {
        var weapons = (int)MathF.Round(Weapons * 100f);
        var combined = (int)MathF.Round((Weapons + Shields) * 100f);
        return index switch { 0 => weapons, 1 => combined - weapons, _ => 100 - combined };
    }

    /// <summary>Moves the shares towards the focus.</summary>
    /// <param name="elapsed">The real time since the last frame, in seconds.</param>
    public void Advance(float elapsed)
    {
        if (Focus == Custom) return;

        var blend = 1f - MathF.Exp(-5f * elapsed);

        for (var i = 0; i < Shares.Length; i++)
        {
            var target = Focus == Balanced ? 1f / 3f : i == Focus ? FocusedShare : (1f - FocusedShare) / 2f;

            Shares[i] += (target - Shares[i]) * blend;
        }
    }
}

/// <summary>A ship on the radar.</summary>
public sealed class Contact(string callsign, ShipClass type, bool hostile)
{
    private const float RangeAmplitude = 0.3f;
    private const float RangeFrequency = 0.15f;

    public string Callsign { get; } = callsign;

    /// <summary>The profile to draw for this ship.</summary>
    public ShipClass Class { get; } = type;

    /// <summary>The class caption displayed in the contact list and target panel.</summary>
    public string Type { get; } = type.ToString().ToUpperInvariant();

    public bool Hostile { get; } = hostile;

    /// <summary>The angle on the scope in radians, counter-clockwise from the right.</summary>
    public float Angle => MathUtil.DegreesToRadians(90f - Bearing);

    /// <summary>Degrees above the horizon in the fixed world frame.</summary>
    public float Elevation { get; private set; }

    /// <summary>The distance as a fraction of the radar's range.</summary>
    public float Distance { get; private set; }

    public float Hull { get; private set; }

    public float Shield { get; private set; }

    /// <summary>The speed the contact closes at, in metres per second. Negative when it opens.</summary>
    public float Closing { get; private set; }

    /// <summary>The bearing in degrees, clockwise from the top of the scope.</summary>
    public float Bearing { get; private set; }

    /// <summary>The range in kilometres.</summary>
    public float Range => Distance * ShipState.RadarRange;

    /// <summary>Beam afterglow for a clockwise sweep, with a continuous fade across north.</summary>
    public float ReturnStrength(float sweep) => MathF.Max(0f, 1f - MathUtil.Mod(Angle - sweep, MathUtil.TwoPi) / 0.54f);

    /// <summary>Samples a past position in today's heading frame so turning never creates a trail.</summary>
    public static Vector2 Track(float time, int index, float heading)
    {
        var angle = MathUtil.DegreesToRadians(90f - RelativeAngle(time, index, heading));
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * RangeFraction(time, index);
    }

    private static float RangePhase(float time, int index) => time * RangeFrequency + index * 2f;

    private static float RangeFraction(float time, int index) => 0.6f + RangeAmplitude * MathF.Sin(RangePhase(time, index));

    private static float RelativeAngle(float time, int index, float heading)
    {
        // The corvette follows a parallel course so it stays in view during the demo.
        var azimuth = index == 0
            ? 163f + 43f * MathF.Sin(time * 0.17f + 0.1f) - 6f * MathF.Sin(time * 0.33f)
            : 90f - MathUtil.RadiansToDegrees(time * (0.08f + 0.04f * index) + index * 1.3f);

        return FlightProjection.RelativeBearing(azimuth, heading);
    }

    internal void Advance(float time, int index, float heading)
    {
        Bearing = RelativeAngle(time, index, heading);
        Elevation = index == 0 ? 12f + 6f * MathF.Sin(time * 0.33f) : 16f * MathF.Sin(time * 0.2f + index);
        Distance = RangeFraction(time, index);

        // Minus the derivative of the distance, in metres per second
        Closing = -RangeAmplitude * RangeFrequency * MathF.Cos(RangePhase(time, index)) * ShipState.RadarRange * 1000f;

        Hull = 0.55f + 0.4f * MathF.Sin(time * 0.05f + index * 1.7f);
        Shield = 0.5f + 0.5f * MathF.Sin(time * 0.3f + index);
    }
}

/// <summary>A wingman and how much of its load is left.</summary>
public sealed class Wingman(string callsign, float value)
{
    public const int Capacity = 63;

    public string Callsign { get; } = callsign;

    public float Value { get; set; } = value;
}

/// <summary>A mode the pilot can switch on, if the ship has it.</summary>
public sealed class Mode(ModeKind kind, bool available = true)
{
    /// <summary>The command, independent of the button caption or position.</summary>
    public ModeKind Kind { get; } = kind;

    public string Name { get; } = kind.ToString().ToUpperInvariant();

    public bool Available { get; internal set; } = available;

    public bool Engaged { get; set; }
}

/// <summary>Who a comms line is from.</summary>
public enum CommsKind
{
    Friendly,
    System,
    Hostile,
}

/// <summary>A line in the comms log.</summary>
public sealed record CommsLine(string Speaker, string Text, CommsKind Kind = CommsKind.Friendly);