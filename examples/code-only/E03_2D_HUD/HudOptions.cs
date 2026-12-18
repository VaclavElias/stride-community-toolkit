using Stride.Core.Mathematics;
using System.Globalization;

namespace E03_2D_HUD;

/// <summary>Launch choices. Changing skin later keeps the current scheme, finish and view.</summary>
internal readonly record struct HudOptions(int SkinIndex, int Scheme, PanelFinish Finish, bool Scenery, bool Terrain, Vector2? Pointer)
{
    internal static HudOptions Parse(string[] args)
    {
        string? Option(string name)
        {
            var at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        var key = Option("--skin");
        var skinIndex = 0;
        for (var i = 0; i < HudSkin.All.Count; i++)
        {
            var candidate = HudSkin.All[i];
            if (candidate == HudSkin.Orbital) skinIndex = i;
            if (!string.Equals(candidate.Key, key, StringComparison.OrdinalIgnoreCase)) continue;

            skinIndex = i;
            break;
        }

        var skin = HudSkin.All[skinIndex];
        var (scenery, terrain) = Option("--background")?.ToLowerInvariant() switch
        {
            "off" => (false, skin.StartWithTerrain),
            "terrain" => (true, true),
            "horizon" => (true, false),
            _ => (skin.StartWithScenery, skin.StartWithTerrain),
        };

        // The scheme menu is ordered 1 to 9, then 0.
        var scheme = int.TryParse(Option("--scheme"), out var digit) && digit is >= 0 and <= 9
            ? (digit + 9) % 10
            : skin.InitialScheme;
        var name = Option("--finish") ?? Option("--glass");
        if (!Enum.TryParse<PanelFinish>(name, ignoreCase: true, out var finish) || !Enum.IsDefined(finish))
        {
            finish = PanelFinish.Lines;
        }

        return new HudOptions(skinIndex, scheme, finish, scenery, terrain, ParsePointer(Option("--pointer")));
    }

    internal static PanelFinish Next(PanelFinish finish) => finish == PanelFinish.Rust ? PanelFinish.Lines : finish + 1;

    private static Vector2? ParsePointer(string? value)
    {
        if (value is null) return null;
        var parts = value.Split(',');
        if (parts.Length != 2) return null;

        var invariant = CultureInfo.InvariantCulture;
        return float.TryParse(parts[0], invariant, out var x) && float.TryParse(parts[1], invariant, out var y) ? new Vector2(x, y) : null;
    }
}