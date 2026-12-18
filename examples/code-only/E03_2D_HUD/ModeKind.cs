namespace E03_2D_HUD;

/// <summary>Commands on the mode panel.</summary>
public enum ModeKind
{
    /// <summary>Vertical take-off and landing.</summary>
    Vtol,

    /// <summary>Landing gear.</summary>
    Gear,

    /// <summary>Target lock.</summary>
    Lock,

    /// <summary>Launches a countermeasure.</summary>
    Decoy,
}