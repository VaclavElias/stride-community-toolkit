using E03_2D_HUD;
using Stride.CommunityToolkit.Engine;
using Stride.CommunityToolkit.Rendering;
using Stride.CommunityToolkit.Rendering.Overlay;
using Stride.CommunityToolkit.Rendering.Text;
using Stride.CommunityToolkit.Shapes;
using Stride.CommunityToolkit.Scripts;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Games;
using Stride.Input;
using Stride.Rendering.Materials.ComputeColors;
using System.Globalization;

// The instruments share one ShapeBatch. A second batch draws the optional background.
// K changes skin, B toggles scenery, V changes the view, G changes glass. F4 shows help. T opens the schemes,
// 1 to 9 and 0 select one. Click a contact, wing tile, mode or power corner. Drag to split power. Q reduces motion. Tab selects
// the next wing tile. Space freezes the ship. A/D turn, W/S pitch, M toggles the demo pilot.
//
// "--skin classic|orbital|vector", "--background horizon|terrain|off", "--scheme 0" and "--glass squares"
// choose the initial presentation.
// "--pointer 0.5,0.5" holds the pointer there, from 0,0 top left to 1,1 bottom right, and clicks
// once: what a screenshot needs to show a hover.

const float ViewHeight = 19f;

var ship = new ShipState();
var skinIndex = SkinFromArguments(args);
Hud[] layouts = [];
FlightBackground? background = null;
TextOverlay? overlay = null;
var hideAfterMenu = false;
var glassSettings = new ComputeFloat4();
CameraComponent? camera = null;
var lastSize = Int2.Zero;
var paused = false;
var time = 0f;
var shapeCount = 0;
var themeIndex = SchemeFromArguments(args, HudSkin.All[skinIndex]);
var glassPattern = GlassFromArguments(args);
var heldPointer = PointerFromArguments(args);
var heldPointerClicked = false;

HudCanvas? canvas = null;
KeyMenu? themeMenu = null;

using var game = new Game();

game.Run(new SceneSetup2D
{
    ClearColor = new Color(5, 7, 12),
    Camera = CameraSetup.Orthographic(orthographicSize: ViewHeight).WithController(),
    Ground = null,
    WindowTitle = "Ship HUD   |   F4 Help   ·   K Skin   ·   V View   ·   B Background   ·   T Colour   ·   G Glass",
    Resizable = true,
    DpiAware = true,
}, start: Start, update: Update);

void Start(Scene scene)
{
    camera = scene.GetCamera();
    var glass = new ComputeShaderClassColor { MixinReference = "HudGlass", CompositionNodes = { ["Settings"] = glassSettings } };
    var shapes = game.AddShapeBatch(fill: glass);

    ship.Advance(0f, 0f, Vector2.Zero);
    canvas = new HudCanvas(game, scene, shapes, HudTheme.All[themeIndex]);

    var view = Option(args, "--background")?.ToLowerInvariant();
    var skin = HudSkin.All[skinIndex];
    background = new FlightBackground(game)
    {
        Enabled = view is null ? skin.Compact : view != "off",
        Terrain = view is null or "off" ? skin.StartWithTerrain : view == "terrain",
    };
    layouts = [.. HudSkin.All.Select(skin => new Hud(ship, skin, background))];
    canvas.SetSkin(layouts[skinIndex].Skin);

    themeMenu = new KeyMenu
    {
        Title = "Scheme",
        ToggleKey = Keys.T,
        TitleColor = Color.Yellow,
        SelectedIndex = themeIndex,
        Items = [.. HudTheme.All.Index().Select(pair => new KeyMenuItem(SchemeKey(pair.Index), pair.Item.Name, () => canvas.Apply(pair.Item)))],
    };

    overlay = TextOverlay.GetOrCreate(game);
    overlay.Visible = false;

    overlay.Position = Anchor.TopLeft;
    overlay.SectionGap = 0;
    overlay.AddSection("HUD", BuildOverlayLines);
}

void Update(Scene scene, GameTime gameTime)
{
    if (camera is null || canvas is null || background is null || themeMenu is null || overlay is null) return;

    var elapsed = (float)gameTime.Elapsed.TotalSeconds;

    var buffer = game.GraphicsDevice.Presenter.BackBuffer;
    var size = new Int2(buffer.Width, buffer.Height);
    if (size != lastSize && size.X > 0 && size.Y > 0)
    {
        var fit = MathF.Max(ViewHeight, (Hud.Width + 1f) * size.Y / size.X);
        camera.OrthographicSize = fit;
        camera.Entity.Get<Basic2DCameraController>()?.DefaultOrthographicSize = fit;
        canvas.InvalidateLayout();
        lastSize = size;
    }

    var wasOpen = themeMenu.IsOpen;
    themeMenu.Update(game.Input);

    if (!wasOpen && themeMenu.IsOpen)
    {
        hideAfterMenu = !overlay.Visible;
        overlay.Visible = true;
    }
    else if (wasOpen && !themeMenu.IsOpen && hideAfterMenu)
    {
        overlay.Visible = false;
    }

    if (game.Input.IsKeyPressed(Keys.K))
    {
        skinIndex = (skinIndex + 1) % layouts.Length;
        canvas.SetSkin(layouts[skinIndex].Skin);
    }

    if (game.Input.IsKeyPressed(Keys.V))
    {
        background.Terrain = !background.Terrain;
        background.Enabled = true;
    }

    if (game.Input.IsKeyPressed(Keys.B)) background.Enabled = !background.Enabled;

    if (game.Input.IsKeyPressed(Keys.Q)) canvas.Quiet = !canvas.Quiet;
    if (game.Input.IsKeyPressed(Keys.Space)) paused = !paused;
    if (game.Input.IsKeyPressed(Keys.Tab)) ship.SelectedWing = (ship.SelectedWing + 1) % ship.Wing.Length;
    if (game.Input.IsKeyPressed(Keys.G)) glassPattern = glassPattern == GlassPattern.Hexagons ? GlassPattern.Lines : glassPattern + 1;

    if (!paused) time += elapsed;

    var pointer = heldPointer ?? game.Input.MousePosition;
    var clicked = heldPointer is null ? game.IsActive && game.Input.IsMouseButtonPressed(MouseButton.Left) : !heldPointerClicked && canvas.Shapes.CanPick;

    heldPointerClicked |= clicked;

    canvas.Begin(time, elapsed, pointer);

    var down = heldPointer is null && game.IsActive && game.Input.IsMouseButtonDown(MouseButton.Left);
    canvas.HandlePointer(ship, clicked, down, clicked || down ? camera.ScreenToWorldPointOnXYPlane(pointer) : null);

    if (!paused)
    {
        if (game.Input.IsKeyPressed(Keys.M)) ship.Flight.TogglePilot();

        var yaw = (game.Input.IsKeyDown(Keys.D) ? 1f : 0f) - (game.Input.IsKeyDown(Keys.A) ? 1f : 0f);
        var pitch = (game.Input.IsKeyDown(Keys.W) ? 1f : 0f) - (game.Input.IsKeyDown(Keys.S) ? 1f : 0f);
        ship.Advance(time, elapsed, new Vector2(yaw, pitch));
    }

    // Power and hover still ease while the simulation is frozen.
    ship.Power.Advance(elapsed);
    glassSettings.Value = new Vector4(time, (float)glassPattern, canvas.Quiet ? 1f : 0f, 0f);
    canvas.Glass = glassPattern;

    layouts[skinIndex].Draw(canvas);
    canvas.End();

    // Read before the frame renders: the batch empties itself once it has drawn
    shapeCount = canvas.Shapes.Count;
}

IReadOnlyList<TextElement> BuildOverlayLines() =>
[
    .. themeMenu?.GetLines() ?? [],
    new(""),
    new("Click", "Contact, wing tile, mode, power corner", Color.Yellow),
    new("Drag", "Distribute power inside the triangle", Color.Yellow),
    new("Tab", "Select the next wing tile", Color.Yellow),
    new("K", $"Skin: {canvas?.Skin.Name}", Color.Yellow),
    new("V", background?.Terrain == true ? "View: wireframe terrain" : "View: orbital horizon", Color.Yellow),
    new("B", background?.Enabled == true ? "Hide scenery" : "Show scenery", Color.Yellow),
    new("G", $"Glass: {glassPattern}", Color.Yellow),
    new(["A", "D"], "Turn left / right", Color.Yellow),
    new(["W", "S"], "Pitch up / down", Color.Yellow),
    new("M", ship.Flight.Manual ? "Resume demo pilot" : "Hold attitude", Color.Yellow),
    new("Q", canvas?.Quiet == true ? "Restore pulses and glass motion" : "Reduce decorative motion", Color.Yellow),
    new("Space", paused ? "Resume" : "Freeze the ship", Color.Yellow),
    new(""),
    new($"{shapeCount} HUD shapes in one draw, {canvas?.LabelCount ?? 0} labels", Color.LightGreen),
    new(background?.Enabled == true ? "Background: one extra draw" : "Background off", Color.LightGreen),
];

static string? Option(string[] arguments, string name)
{
    var at = Array.IndexOf(arguments, name);

    return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
}

static int SkinFromArguments(string[] arguments)
{
    var key = Option(arguments, "--skin") ?? HudSkin.Orbital.Key;

    for (var i = 0; i < HudSkin.All.Count; i++)
    {
        if (string.Equals(HudSkin.All[i].Key, key, StringComparison.OrdinalIgnoreCase)) return i;
    }

    return 0;
}

// Schemes are listed in the order of their keys: 1 to 9, then 0
static Keys SchemeKey(int index) => index < 9 ? Keys.D1 + index : Keys.D0;

static int SchemeFromArguments(string[] args, HudSkin skin)
{
    var at = Array.IndexOf(args, "--scheme");

    if (at < 0 || at + 1 >= args.Length || !int.TryParse(args[at + 1], out var key) || key is < 0 or > 9)
    {
        return skin.InitialScheme;
    }

    return key == 0 ? 9 : key - 1;
}

static GlassPattern GlassFromArguments(string[] args)
{
    var at = Array.IndexOf(args, "--glass");

    return at >= 0 && at + 1 < args.Length && Enum.TryParse<GlassPattern>(args[at + 1], ignoreCase: true, out var pattern) && Enum.IsDefined(pattern) ? pattern : GlassPattern.Lines;
}

static Vector2? PointerFromArguments(string[] args)
{
    var at = Array.IndexOf(args, "--pointer");

    if (at < 0 || at + 1 >= args.Length) return null;

    var parts = args[at + 1].Split(',');

    if (parts.Length != 2) return null;

    var invariant = CultureInfo.InvariantCulture;

    return float.TryParse(parts[0], invariant, out var x) && float.TryParse(parts[1], invariant, out var y) ? new Vector2(x, y) : null;
}

/*
---example-metadata
slug: hud
title:
  en: Ship HUD
  cs: HUD lodi
level: Intermediate
category: Shapes
complexity: 3
order: 76
description:
  en: |-
    Pilot a ship with three cockpit skins, Classic, Orbital Dawn and Vector Night. The radar, contacts table,
    sight and wireframe display follow one target, with range, relative bearing and closing speed.
    Click a contact to select it, press LOCK to acquire it or deploy a DECOY. Drag inside the power
    triangle to change acquisition time, shield recovery and thrust. Its corners are presets.
    A/D turn, W/S pitch and M hands control back to the demo pilot. Space pauses and Tab cycles
    wingmen. K changes skin, T then 1–9 or 0 selects a colour scheme and G cycles four glass patterns.
    Switch between a procedural horizon and wireframe terrain with V, hide the scenery with B or
    reduce decorative motion with Q. F4 shows help. HUD shapes use one draw, scenery adds one
    when enabled and world text renders separately.
  cs: |-
    Stejné přístroje můžete ovládat ve třech vzhledech Classic, Orbital Dawn a Vector Night.
    Radar, tabulka kontaktů, zaměřovač a drátěný model sledují jeden cíl a zobrazují vzdálenost,
    relativní azimut a rychlost přibližování. Kliknutím vyberte kontakt, tlačítkem LOCK jej zaměřte
    a tlačítkem DECOY vypusťte návnadu. Tažením v trojúhelníku rozdělíte energii mezi zbraně,
    štíty a motory. V rozích jsou předvolby. A/D mění kurz, W/S sklon, M vrací řízení autopilotovi.
    Mezerník pozastaví simulaci a Tab přepíná členy letky. K mění vzhled, T a poté 1–9 nebo 0
    volí barevné schéma a G střídá čtyři vzory skla. V přepíná mezi horizontem a drátěným terénem,
    B skryje pozadí a Q omezí dekorativní animace. F4 zobrazí nápovědu. Tvary HUD se vykreslí
    jedním voláním, zapnuté pozadí přidá další a text se vykresluje samostatně.
concepts:
  - Splitting a HUD into one widget per file, each drawing inside the rectangle it is given
  - A shared widget layout with skin-specific spacing, typography, frames and dials
  - An immediate-mode canvas - labels created on first use and hidden when not drawn
  - Hover and click through ShapeBatch picking - tag a shape, ask the batch what is under the pointer
  - Invisible tagged discs as hit areas for small things
  - A shader class as the batch's fill source, sampled only by the shapes drawn as textured
  - Four glass patterns selected by shader composition and an optional procedural background pass
  - An angular sector gradient for the radar sweep
  - Projecting contacts into the pilot's view and steering in place
  - Picking the previous frame before updating a single simulation for all three skins
  - A theme that answers roles, so one scheme can colour by function
  - Values that ease towards their target for hover, selection and a fade-in on a scheme change
  - A trace sampled as a function of time, so it scrolls every frame
  - Additive glows for the things that emit light
tags:
  - 2D
  - Shapes
  - Text
  - HUD
  - Themes
  - Gauges
  - Radar
  - Picking
  - Shaders
related:
  - E03_2D_Panels
  - E03_3D_WorldText
  - E11_3D_ShapeBatch_Gallery
enabled: true
created: 2026-09-06
---
*/