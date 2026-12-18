namespace E03_2D_HUD;

/// <summary>
/// Names one thing on the HUD: a label, a shape the pointer can find, a value that animates.
/// </summary>
/// <param name="Name">The widget it belongs to.</param>
/// <param name="Part">Which piece of the widget, such as "title" or "hover". Empty for the widget itself.</param>
/// <param name="Index">Which item, where the widget has several. -1 where it has one.</param>
public readonly record struct HudId(string Name, string Part = "", int Index = -1)
{
    /// <summary>Apply the command before any instrument reads the ship this frame.</summary>
    public void Activate(ShipState ship)
    {
        switch (Name, Part, Index)
        {
            case ("radar" or "contacts", "", >= 0):
                ship.TargetIndex = Index;
                break;
            case ("wing", "", >= 0):
                ship.SelectedWing = Index;
                break;
            case ("modes", "", >= 0) when ship.Modes[Index].Available:
                ship.ActivateMode(Index);
                break;
            case ("power", "balance", _):
                ship.Power.Focus = PowerState.Balanced;
                break;
            case ("power", "", >= 0):
                ship.Power.Focus = Index;
                break;
        }
    }

    public static implicit operator HudId(string name) => new(name);
}