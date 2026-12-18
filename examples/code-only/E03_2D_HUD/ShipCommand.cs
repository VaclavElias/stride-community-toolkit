namespace E03_2D_HUD;

/// <summary>An action to apply before any instrument reads the ship. The default is a passive hit.</summary>
internal readonly record struct ShipCommand(ShipAction Action, int Index);

internal enum ShipAction
{
    None,
    SelectTarget,
    SelectWing,
    ActivateMode,
    FocusPower,
}