**GFX-09 · [Live reflections](../reflections.md#live-reflections), December 24, 2026.**

- `Scene.LiveReflections` holds up to four `LiveReflection` probes that the host draws while the game runs. A car or a character stays in a puddle or a polished floor after it has left the picture.
- Each of the six faces keeps a picture of what stands still and draws what moves over a copy of it. `Scene.LiveReflectionBudget` is the most faces that one frame draws. One turn renews scenery and the others follow movement, longest wait first. With the default of six, one probe is always current. With three, a reflection is at most three frames old.
- A new probe and the frame after `ResetHistory()` draw all six faces, so a seek shows the picture that playing shows.
- The lit shader follows the mirror ray through the distances that the probe saw. Reflections lie where the object stands instead of on the walls of a box. Rough surfaces read blurred pictures. The steps get shorter where a ray comes close to something, so the top of a car is not cut off. With temporal anti-aliasing the rays vary by a texel of the probe, which smooths edges.
- `StaticGeometry`, `LodGroup`, voxels and terrain keep what a live reflection in view shows, although the camera does not see it. Put the probe in the scene before their `AppendVisible`.
- Scenes without a live reflection use the same programs as before and draw nothing for it. Turning one on or off after `Prepare` builds no program.
- Lit surface shaders that an earlier version prepared still work, except in a scene with a live reflection. The error names `mantis prepare`.
- The 16 samples with prepared surfaces are prepared again. The names in the lit template that this adds are not plain lowercase words, so parameters of games such as `bend` stay free.

```sh
dotnet test tests/Mantis.Tests --filter "LiveReflectionTests|ReflectionTests"
dotnet run tests/live-reflections-smoke.cs
dotnet run tests/reflections-smoke.cs
dotnet run tests/shader-stalls.cs
```

On llvmpipe and in Chromium with SwiftShader, the reflection of the red car and its mirrored place share 0.80 to 0.85 of the pixels of either, and those of the thin person 0.52 to 0.78. The rest is mostly the edge, where one pixel of a face covers several pixels of the picture. Frame times on real graphics hardware are not measured yet.

Next: show it in a scene with a street and a polished floor.
