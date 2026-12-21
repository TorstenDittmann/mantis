# Contact shadows and shared camera depth

[`LIT-01` and `GFX-06`](../high-end-3d.md#high-end-3d-rendering) · [Sun shadows](../sun-shadows.md#contact-shadows) · [Temporal anti-aliasing](../temporal-antialiasing.md#share-camera-depth)

A short contact ray aimed toward a low sun could sample its own receiver at distance. This darkened a broad region that moved with the eye. The lit shader now fades unresolved rays, reconstructs hits at texel centres and rejects the receiver plane. A raster-depth check also covers large triangles clipped by the frustum.

The shared depth and motion path now ignores materials that write no depth, just as the separate passes do. A background sky can leave depth untouched while the world retains a single geometry pass for camera depth and velocity.

## Verification on macOS

- `dotnet run tests/cascades-smoke.cs` passed 131 frames on native Metal and Chrome. Switching contacts on produced no differences of 3/255 or more over bare tiles at 12 m and 85 m or a single 1,200 m slab at 12 m. Nearby casters still darkened 46 pixels.
- `dotnet run tests/vertex-smoke.cs` passed on both hosts with an unlit sky and a moving meadow. The shared path remained enabled and matched the separate path.
- `dotnet build -c Release` and `dotnet test -c Release --no-build` passed with 1,047 tests. The surface, mapped and screen smoke tests passed.

Run `mantis prepare` for projects with custom surface functions to pick up the changed template. The four checked-in projects with prepared surfaces were refreshed, using the web target for BridgeWakes. Windows and Linux were not tested.
