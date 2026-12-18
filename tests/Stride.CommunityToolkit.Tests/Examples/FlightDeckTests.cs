using E03_2D_HUD;
using Stride.Core.Mathematics;
using Xunit;

namespace Stride.CommunityToolkit.Tests.Examples;

public class FlightDeckTests
{
    [Theory]
    [InlineData(120, 90, 30)]
    [InlineData(120, 120, 0)]
    [InlineData(120, 130, 350)]
    [InlineData(1, 359, 2)]
    [InlineData(359, 1, 358)]
    public void RadarIsHeadingUp(float azimuth, float heading, float expected)
    {
        Assert.Equal(expected, FlightProjection.RelativeBearing(azimuth, heading));
    }

    [Theory]
    [InlineData(0, 0, true, 0)]
    [InlineData(30, 0, true, 1)]
    [InlineData(350, 0, true, -1)]
    [InlineData(90, 0, false, 1)]
    [InlineData(180, 0, false, 1)]
    [InlineData(270, 0, false, -1)]
    [InlineData(0, 80, false, 0)]
    public void CuePointsTowardsTheContact(float bearing, float elevation, bool visible, int horizontalSign)
    {
        var view = new FlightProjection(10f, 0f);
        var limits = new Vector2(5f, 3f);

        Assert.Equal(visible, view.Project(bearing, elevation, limits, out var offset));
        Assert.Equal(horizontalSign, Math.Sign(offset.X));
        Assert.InRange(MathF.Abs(offset.X), 0, limits.X + MathUtil.ZeroTolerance);
        Assert.InRange(MathF.Abs(offset.Y), 0, limits.Y + MathUtil.ZeroTolerance);
        if (!visible) Assert.True(MathUtil.NearEqual(MathF.Abs(offset.X), limits.X) || MathUtil.NearEqual(MathF.Abs(offset.Y), limits.Y));
    }

    [Fact]
    public void PitchMovesTheLadderAndContactTogether()
    {
        var view = new FlightProjection(10f, 10f);

        Assert.True(view.Project(0f, 0f, new Vector2(4f), out var offset));
        Assert.True(offset.Y < 0f);
        Assert.Equal(view.LadderOffset(0f), offset.Y, 5);
    }

    [Fact]
    public void TurningChangesBearingButPreservesRangeAndClosingSpeed()
    {
        var ship = new ShipState();
        ship.Advance(0f, 0f, Vector2.Zero);
        var range = ship.Target.Range;
        var closing = ship.Target.Closing;
        var bearing = ship.Target.Bearing;

        ship.Advance(0f, 1f, Vector2.UnitX);

        Assert.True(ship.Flight.Manual);
        Assert.Equal(FlightProjection.RelativeBearing(bearing, 42f), ship.Target.Bearing, 3);
        Assert.Equal(range, ship.Target.Range);
        Assert.Equal(closing, ship.Target.Closing);
    }

    [Fact]
    public void ManualPilotWrapsHeadingClampsPitchAndReturnsWithoutJumping()
    {
        var ship = new ShipState();
        ship.Advance(4f, 4f, new Vector2(-1f, 1f));

        Assert.Equal(342f, ship.Flight.Heading);
        Assert.Equal(80f, ship.Flight.Pitch);
        ship.Advance(5f, 1f, Vector2.Zero);
        Assert.Equal(342f, ship.Flight.Heading);

        ship.Flight.TogglePilot();
        ship.Advance(5.01f, 0.01f, Vector2.Zero);

        Assert.False(ship.Flight.Manual);
        Assert.Equal(342f, ship.Flight.Heading, 3);
        Assert.Equal(80f, ship.Flight.Pitch, 3);
    }

    [Fact]
    public void SelectionWorksEvenWithoutAdvancingTime()
    {
        var ship = new ShipState();
        new HudId("contacts", Index: 1).Activate(ship);
        Assert.Equal("BADGER", ship.Target.Callsign);
        new HudId("radar", Index: 0).Activate(ship);
        Assert.Equal("RAIDER-1", ship.Target.Callsign);

        new HudId("modes", Index: 0).Activate(ship);
        Assert.False(ship.Modes[0].Engaged);
        new HudId("power", Index: 1).Activate(ship);
        Assert.Equal(1, ship.Power.Focus);
        new HudId("power", "balance").Activate(ship);
        Assert.Equal(PowerState.Balanced, ship.Power.Focus);
    }

    [Fact]
    public void LockSurvivesReselectionButChangingTargetReleasesIt()
    {
        var ship = new ShipState();
        ship.ActivateMode(2);
        ship.Advance(0.5f, 0.5f, Vector2.Zero);
        Assert.InRange(ship.LockProgress, 0.39f, 0.41f);
        ship.Advance(2f, 1.5f, Vector2.Zero);
        new HudId("radar", Index: 0).Activate(ship);
        Assert.Equal(1f, ship.LockProgress);
        Assert.Contains("RAIDER-1", ship.Report!.Text);

        new HudId("wing", Index: 3).Activate(ship);
        Assert.Equal(-1, ship.FindContact(ship.Wing[ship.SelectedWing].Callsign));
        Assert.Equal(1f, ship.LockProgress);
        new HudId("contacts", Index: 1).Activate(ship);
        Assert.Equal(0f, ship.LockProgress);
        Assert.False(ship.Modes[2].Engaged);
    }

    [Fact]
    public void DecoysAreSpentOnPressOnly()
    {
        var ship = new ShipState();
        ship.Advance(45f, 45f, Vector2.Zero);
        Assert.Equal(48, ship.Decoys);
        ship.ActivateMode(3);
        Assert.Equal(47, ship.Decoys);
        Assert.Equal(1f, ship.DecoyLife);
        ship.Advance(47f, 2f, Vector2.Zero);
        Assert.Equal(0f, ship.DecoyLife);
        for (var i = 0; i < 50; i++) ship.ActivateMode(3);
        Assert.Equal(0, ship.Decoys);
        Assert.False(ship.Modes[3].Available);
    }

    [Fact]
    public void PowerAffectsAcquisitionShieldAndThrust()
    {
        static ShipState Sample(Vector3 power)
        {
            var ship = new ShipState();
            ship.Power.Allocate(power);
            ship.ActivateMode(2);
            ship.Advance(10f, 0.5f, Vector2.Zero);
            return ship;
        }

        var balanced = Sample(new Vector3(1f / 3f));
        Assert.True(Sample(Vector3.UnitX).LockProgress > balanced.LockProgress);
        Assert.True(Sample(Vector3.UnitY).Systems.Shield > balanced.Systems.Shield);
        Assert.True(Sample(Vector3.UnitZ).Systems.Thrust > balanced.Systems.Thrust);
    }

    [Fact]
    public void DragClampsToEdgesAndRoundedSharesAlwaysTotalOneHundred()
    {
        var triangle = new PowerTriangle(new(0f, MathF.Sqrt(3f)), new(-1f, 0f), new(1f, 0f));
        Assert.Equal(Vector3.UnitX, triangle.Weights(new(0f, 4f)));
        Assert.Equal(Vector3.UnitY, triangle.Weights(new(-3f, -1f)));
        Assert.Equal(Vector3.UnitZ, triangle.Weights(new(3f, -1f)));
        Assert.Equal(new Vector3(0f, 0.5f, 0.5f), triangle.Weights(new(0f, -1f)));

        var power = new PowerState();
        for (var x = -15; x <= 15; x++)
        {
            for (var y = -10; y <= 20; y++)
            {
                power.Allocate(triangle.Weights(new(x * 0.1f, y * 0.1f)));
                power.Advance(1f);
                Assert.All(power.Shares, value => Assert.InRange(value, 0f, 1f));
                Assert.Equal(1f, power.Shares.Sum(), 5);
                Assert.Equal(100, power.Percent(0) + power.Percent(1) + power.Percent(2));
            }
        }
    }

    [Fact]
    public void SweepAndTrackUseTheSameHeadingFrame()
    {
        var ship = new ShipState();
        ship.Advance(2f, 2f, Vector2.UnitX);
        var contact = ship.Target;

        var point = Contact.Track(2f, 0, ship.Flight.Heading);
        Assert.Equal(contact.Distance, point.Length(), 5);
        Assert.Equal(MathF.Cos(contact.Angle), point.X / contact.Distance, 5);
        Assert.Equal(MathF.Sin(contact.Angle), point.Y / contact.Distance, 5);
        Assert.Equal(1f, contact.ReturnStrength(contact.Angle));
        Assert.Equal(0f, contact.ReturnStrength(contact.Angle + 0.01f));
        Assert.Equal(contact.ReturnStrength(contact.Angle - 0.2f), contact.ReturnStrength(contact.Angle - 0.2f - MathUtil.TwoPi), 5);
    }
}