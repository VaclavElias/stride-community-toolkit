# Release Notes

The changes, new features and fixes in each release of the **Stride Community Toolkit**.

## What to Expect

The toolkit moves faster than the Stride Game Engine, so expect frequent releases, and breaking changes between them while it is in preview.

## 1.0.0.0-preview.71

## What's Changed

### 💥 Breaking Changes

- `Buffer.SetDataPinned(commandList, span)` and its class `BufferExtensions` are removed; call `buffer.SetData(commandList, span)`. Stride 4.4.3 pins the span itself in its Direct3D 11 upload, which was the helper's only job.

### 🎉 New Features

### 🐞 Bug Fixes

### 🎓 Examples

- `E02_3D_GiveMeACube_SimulationUpdate` has the scene of `E02_3D_GiveMeACube` again: 27 loose cubes on 30 slots around the orbit, a gap where the orbiting cube starts, and the left mouse button grabs them.