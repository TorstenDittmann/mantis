**Lines and filled shapes in the interface**

- [Hud](../../src/Mantis.Rendering/HudShapes.cs) draws lines, polylines with round joins, arcs, rings and filled polygons, convex or concave. No Man's Village needs them for its compass, hit markers and map routes, which it builds from its own triangles today.
- A segment or an arc is one instance, and [ui.frag.wgsl](../../src/Mantis.Graphics/Shaders/ui.frag.wgsl) finds its coverage from the distance to its center line. Each pixel of a polyline belongs to its nearest segment, so a translucent route keeps one opacity through its joins. Polygons are triangles plus an edge strip that is one pixel wide.
- Shapes share a draw with panels, text and images and follow the clip rectangle, the draw order and the alpha of their color. The host passes the target's size in pixels to the interface program, so edges are one pixel soft at every scale.
- The HUD has no rotation, so there is none for shapes to follow. Games turn the points or an arc's start angle. A translucent polyline still blends twice where it crosses itself.

Verification on Linux with Lavapipe and Chromium's SwiftShader WebGPU:

- `dotnet run tests/shapes-smoke.cs` draws a compass, a hit marker, routes, arcs and polygons at one and two pixels per unit on both hosts, and compares every pixel with a reference that samples the exact outlines 144 times per pixel.
- `HudTests` check that a polygon's triangles cover its outline exactly once in either direction.

Not tested on a hardware GPU. Next: the slice in No Man's Village can replace its `Canvas.cs`.
