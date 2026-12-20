---
generated: true
slug: hud
---

# Ship HUD

Pilot a ship with three cockpit skins, Classic, Orbital Dawn and Vector Night. The radar, contacts table,
sight and wireframe display follow one target, with range, relative bearing and closing speed.
Click a contact to select it, press LOCK to acquire it or deploy a DECOY. Drag inside the power
triangle to change acquisition time, shield level and thrust. Its corners are presets.
A/D turn, W/S pitch and M hands control back to the demo pilot. Space pauses and Tab cycles
wingmen. K changes skin, T then 1 to 9 or 0 selects a colour scheme and G cycles five panel finishes.
Try the theme-coloured wear with `--finish rust`.
Switch between a procedural horizon and wireframe terrain with V, hide the scenery with B or
hold decorative motion with Q. F4 shows help. HUD shapes use one draw, scenery adds one
when enabled and world text renders separately.

The `Program.cs` file shows how to:

- Splitting a HUD into one widget per file, each drawing inside the rectangle it is given
- A shared widget layout with skin-specific spacing, typography, frames and dials
- FitTo keeps the whole cockpit in view on resize and batch order puts scenery behind the instruments
- An immediate-mode canvas - labels created on first use and hidden when not drawn
- Hover and click through ShapeBatch picking - tag a shape, ask the batch what is under the pointer
- Invisible tagged discs as hit areas for small things
- A shader class as the batch's fill source, sampled only by the shapes drawn as textured
- Five panel finishes tinted by the active scheme and an optional procedural background pass
- An angular sector gradient for the radar sweep
- Projecting contacts into the pilot's view and steering in place
- Picking the previous frame before updating a single simulation for all three skins
- A theme that answers roles, so one scheme can colour by function
- Values that ease towards their target for hover, selection and a fade-in on a scheme change
- A trace sampled as a function of time, so it scrolls every frame
- Additive glows for the things that emit light

![Ship HUD](media/hud.webp)

View on [GitHub](https://github.com/stride3d/stride-community-toolkit/tree/main/examples/code-only/E03_2D_HUD).

[!code-csharp[](../../../../examples/code-only/E03_2D_HUD/Program.cs?start=1&end=198)]