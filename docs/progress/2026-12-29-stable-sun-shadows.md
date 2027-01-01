**Keep the sun shadow grid steady on a long view**

With the near plane a centimeter from the eye and the horizon two kilometers away, the float view-projection matrix can tilt the reconstructed far plane enough to move a cascade center by 45 cm. [SunCascades](../../src/Mantis.Rendering/SunShadows.cs) now intersects that plane on the center ray and advances the four corner rays to each split in parallel planes. Stable maps round the input to split placement to a millimeter. Temporal frames select cascades along the same unjittered axis used to fit them. The filter, atlas size and draw passes stay the same.

The [benchmark](../../benchmarks/sun-cascades.cs) turns the camera for 240 frames, refitting every frame to expose any scale changes. At the origin, the last cascade changed scale 85 times with the default camera distances and 172 times with the 1 cm and 2 km planes. All four cascades held their scale on all eight runs after the fix. In a separate run retaining maps with the default cache margin, the latter case went from four changes to zero.

The [yard test](../../tests/cascades-smoke.cs) compares the same six views with the far plane at 80 m and 2 km. Shadows end at 40 m. On native SwiftShader, extending the horizon changed up to 460 pixels by more than 2/255 before the fix. Afterward all six comparisons had zero such pixels on both desktop and Chromium.

```sh
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/sun-cascades.cs
dotnet run -c Release tests/cascades-smoke.cs
dotnet run -c Release tests/examples-smoke.cs -- Meridian
```

The benchmark-only commit `62434d4f3` runs the original fit. Six Release runs per build in alternating order gave a median across the 48 case results of 580 ns before and 575 ns after for four cascades, with zero managed allocations in both. The ranges overlap. This measures CPU fitting only. No physical GPU timings were collected.

All 3,000 Release tests passed. Meridian replayed both walks and Outpost verified and completed at tick 270. The 143-frame desktop and Chromium cascade checks passed, including static cache reuse, thin casters, contact shadows and the unsnapped control.
