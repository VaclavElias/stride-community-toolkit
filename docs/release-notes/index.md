# Release Notes

The changes, new features and fixes in each release of the **Stride Community Toolkit**.

## What to Expect

The toolkit moves faster than the Stride Game Engine, so expect frequent releases, and breaking changes between them while it is in preview.

## 4.4.4.1-preview

## What's Changed

### 💥 Breaking Changes

- The package version follows Stride: this release is `4.4.4.1-preview`, where the last one was `1.0.0-preview.70`. The first three numbers are the Stride version the packages are built for, and the fourth counts the toolkit's releases on it. A reference pinned to `1.0.0-preview.N`, or floating over `1.0.0-preview.*`, stays on the old line until it names the new version.
- Built against Stride 4.4.4 (was 4.4.3). What a game's own shaders see: a `bool` in a `cbuffer` or a structured buffer takes 4 bytes, so the C# struct that fills it uses `uint`, and `Buffer<bool>` is an error; the initial value of a `static` is computed when the shader starts and can no longer read streams or call a method another shader overrides; a texture, sampler or buffer declared inside a `cbuffer` is an error and belongs in an `rgroup`; a `cbuffer` member after an array is packed into the array's last element; `sampler` as a type is written `SamplerState`. The toolkit's shaders needed no change. Elsewhere: Vulkan needs the `scalarBlockLayout` device feature, macOS is Apple silicon only, a vsync change applies on the next frame, a light whose shadow map cannot be made renders unshadowed where it threw, and `PerfMonitor`'s draw call and triangle counts are higher because the engine now counts every command list. The engine's own notes: [Stride 4.4.4](https://github.com/stride3d/stride/releases/tag/releases/4.4.4).
- `Buffer.SetDataPinned(commandList, span)` and its class `BufferExtensions` are removed; call `buffer.SetData(commandList, span)`. Stride 4.4.3 pins the span itself in its Direct3D 11 upload, which was the helper's only job.

### 🎉 New Features

#### Fit an orthographic camera on resize

| Before | After | Note |
|---|---|---|
| A fixed view height could crop the sides of a playfield on narrow windows. | [`CameraSetup.Orthographic().FitTo(worldSize)`](../manual/code-only/scene-setup.md#fit-a-playfield-to-the-window) keeps both dimensions in view. | The fit works without a controller. With one, H restores the latest fit and smoothing respects it. |

#### Order shape batches

| Before | After | Note |
|---|---|---|
| Overlapping batches relied on the compositor's sort order. | Use [`AddShapeBatch(order: -10)`](../manual/rendering/shape-batch.md#order-overlapping-batches) to draw behind default batches or change `batch.Order` at runtime. | Lower values draw first within a view and stage. Ties retain Stride's order. The screen grid and fade use the last two orders. |

#### Angular gradients for ShapeBatch

| Before | After | Note |
|---|---|---|
| Fill gradients ran along a straight line. | Set `Gradient.Kind = GradientKind.Angular` with an end colour to follow a sector, annulus or filled arc. | Linear gradients remain the default. `Gradient.Set()` and `Gradient.Clear()` restore linear interpolation. See [ShapeBatch](../manual/rendering/shape-batch.md#follow-a-sweep-with-a-gradient) and the gauge in `E03_2D_Panels`. |

### 🐞 Bug Fixes

- With smoothing off, `Basic2DCameraController` zooms from the camera's current orthographic size, including a size set by the game. The first wheel step after `FitTo` also respects fits outside the configured zoom range.
- `SoundEmitterScript` no longer writes the engine's internal emitter matrix, which Stride 4.4.4 removed: the engine builds it from the emitter's position, forward and up, so HRTF sound no longer changes with the scale of the emitting entity.

### 📄 Docs

- Getting Started explains the version scheme, and the engine-only pages reference Stride 4.4.4.
- Engine Patterns has a section on transform conventions: an entity's forward is -Z, `Quaternion.LookRotation` aims +Z, what a child inherits from a rotated and scaled parent, and the helpers that take world-space input.

### 🎓 Examples

#### Camera and layer examples

| Before | After | Note |
|---|---|---|
| Narrow windows could crop Pong's paddles or the outer Panels columns. | Pong, Panels and Ship HUD use `FitTo`. | Press I in Panels for details or F1 in Pong for controls. Both start collapsed to leave the content visible. |
| The gallery used depth testing to compare two rings. | Press O at the Overlay batch station to swap the rings' draw order. | The pillar still hides only the cyan ring. Split Screen also draws its divider in a separate batch above both feeds. |

#### Ship HUD flight deck

| Before | After | Note |
|---|---|---|
| `E03_2D_HUD` had one cockpit and a self-flying ship. | Orbital Dawn opens over a procedural horizon. K cycles the three skins, V changes scenery and B hides it. | Start with `--skin classic` for individual instruments on black, without the outer frame. |
| The two glass patterns used the current scheme. | G cycles lines, squares, dots, hexagons and rust. All five follow the ten colour schemes. | Use `--finish rust` for subtle wear around panel edges. `--glass` still works. |
| The sight moved independently of the selected contact. | A/D and W/S turn and pitch in place. Range, relative bearing and closing speed follow the same contact in every view. | M toggles the demo pilot. Space pauses. F4 shows help. |
| Power used presets and the decoy counter ran on a clock. | Drag to split power, acquire a target with LOCK or spend a decoy with DECOY. | Corner presets, centre reset, wing selection and contact picking remain available. |

- `E02_3D_GiveMeACube_SimulationUpdate` has the scene of `E02_3D_GiveMeACube` again: 27 loose cubes on 30 slots around the orbit, a gap where the orbiting cube starts, and the left mouse button grabs them.

### 🔧 Engineering

- The gold images are captured on a pinned WARP: the gold scenes project references `Microsoft.Direct3D.WARP` 1.0.22, the version Stride's own tests use, and loads it in place of the copy in Windows, so a Windows update no longer moves a golden. All 13 goldens were captured again on it.
- `build/run-hidden.cs` runs a command on a Windows desktop that is never shown, so a capture or gold-image run no longer takes the keyboard focus from the window being typed into.
- The publish workflow accepts `<Stride version>.N-preview` and refuses a version that does not start with the `StrideVersion` the packages are built for.
- The two `System.Security.Cryptography.Pkcs` audit suppressions are removed; Stride 4.4.4 references a fixed version.