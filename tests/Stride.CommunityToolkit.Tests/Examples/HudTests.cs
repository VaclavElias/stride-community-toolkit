using E03_2D_HUD;
using Stride.Core.Mathematics;
using Xunit;

namespace Stride.CommunityToolkit.Tests.Examples;

public class HudTests
{
    [Fact]
    public void UnknownOptionsUseTheChosenSkinsDefaults()
    {
        Assert.Equal(HudOptions.Parse([]), HudOptions.Parse(["--skin", "missing", "--background", "bad", "--finish", "bad"]));
        Assert.Equal(HudSkin.Orbital, HudSkin.All[HudOptions.Parse([]).SkinIndex]);

        var classic = HudOptions.Parse(["--skin", "CLASSIC", "--background", "bad"]);
        Assert.False(classic.Scenery);
        var vector = HudOptions.Parse(["--skin", "vector", "--background", "bad", "--scheme", "11"]);
        Assert.True(vector.Scenery);
        Assert.True(vector.Terrain);
        Assert.Equal(HudSkin.Vector.InitialScheme, vector.Scheme);
    }

    [Fact]
    public void LaunchOverridesAreIndependent()
    {
        var options = HudOptions.Parse(["--skin", "vector", "--scheme", "0", "--glass", "rust", "--background", "off"]);
        Assert.Equal(9, options.Scheme);
        Assert.Equal(PanelFinish.Rust, options.Finish);
        Assert.False(options.Scenery);
        Assert.True(options.Terrain);

        var custom = HudOptions.Parse(["--skin", "classic", "--finish", "RuSt", "--background", "terrain"]);
        Assert.Equal(PanelFinish.Rust, custom.Finish);
        Assert.True(custom.Terrain);
        Assert.True(custom.Scenery);
    }

    [Fact]
    public void AllFinishesCycleOnceAndAcceptBothLaunchSpellings()
    {
        var finish = PanelFinish.Lines;
        foreach (var pattern in Enum.GetValues<PanelFinish>())
        {
            Assert.Equal(pattern, finish);
            Assert.Equal(pattern, HudOptions.Parse(["--glass", pattern.ToString()]).Finish);
            Assert.Equal(pattern, HudOptions.Parse(["--finish", pattern.ToString()]).Finish);
            finish = HudOptions.Next(finish);
        }

        Assert.Equal(PanelFinish.Lines, finish);
    }

    [Fact]
    public void OnlyThePortionOfTheLadderUnderTheTargetOrLabelIsMasked()
    {
        var target = new Vector2(1.6f, 2f);
        var label = new Vector2(3.15f, 3.05f);
        var bracket = SightWidget.Obstruction(target.Y, target, label);
        var caption = SightWidget.Obstruction(label.Y, target, label);
        Assert.InRange(bracket.Left, 1f, 1.1f);
        Assert.InRange(bracket.Right, 2.1f, 2.2f);
        Assert.True(caption.Left > 0f);
        Assert.True(caption.Right > 4f);
        Assert.True(float.IsPositiveInfinity(SightWidget.Obstruction(-1f, target, label).Left));
    }

    [Fact]
    public void AButtonCanBecomeADragAndCaptureEndsOnReleaseOrCancellation()
    {
        var pointer = new HudPointer();
        var drag = new DragTarget();
        var command = new ShipCommand(ShipAction.FocusPower, 1);
        var corner = new HudHit("corner", command, Drag: drag);
        var other = new HudHit("other", new ShipCommand(ShipAction.SelectTarget, 1), Contact: 1);

        Assert.Equal(command, pointer.Update(corner, true, true, Vector2.Zero));
        Assert.Equal(default, pointer.Update(other, false, true, new Vector2(0.01f)));
        Assert.Null(drag.Value);
        pointer.Update(other, false, true, Vector2.UnitX);
        Assert.Equal(Vector2.UnitX, drag.Value);
        Assert.Equal(corner, pointer.Hovered);

        pointer.Update(other, false, false, null);
        pointer.Update(other, false, true, Vector2.UnitY);
        Assert.Equal(Vector2.UnitX, drag.Value);
        Assert.Equal(other, pointer.Hovered);

        pointer.Update(new HudHit("split", Drag: drag), true, true, Vector2.One);
        Assert.Equal(Vector2.One, drag.Value);
        pointer.Cancel();
        Assert.Null(pointer.Hovered);
        pointer.Update(null, false, true, Vector2.UnitY);
        Assert.Equal(Vector2.One, drag.Value);
    }

    [Fact]
    public void AHitHasOneActionIndependentOfItsWidgetName()
    {
        var pointer = new HudPointer();
        var ship = new ShipState();
        var hit = new HudHit("any panel", new ShipCommand(ShipAction.ActivateMode, 3));
        ship.Apply(pointer.Update(hit, true, true, Vector2.Zero));
        ship.Apply(pointer.Update(hit, false, true, Vector2.Zero));
        ship.Apply(pointer.Update(hit, false, false, null));
        Assert.Equal(47, ship.Decoys);
    }

    private sealed class DragTarget : IHudDrag
    {
        internal Vector2? Value { get; private set; }

        public void Drag(Vector2 position) => Value = position;
    }
}