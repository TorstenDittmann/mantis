# First Light

First Light is a silent real-time Mantis scene for Apple Silicon and [WebGL 2 browsers](Web/). The camera settles on the sunrise after about 33 seconds. Water, mist, hair, cloth and foliage keep moving while the camera holds. Press R to replay. The native app includes the .NET runtime, loads the texture maps locally and renders with Metal. The [browser build](Web/#build-on-macos) uses WebAssembly AOT and WebGL 2.

## Controls

| Input | Action |
| --- | --- |
| Space | Pause or resume simulation |
| 1 / 2 / 3 / 4 | Jump to the forest, the knight, the waterfall overlook or the sunrise |
| 5 | Track the boots at ground level, then rise into the normal shot |
| 6 | Hold the waterfall view while the water, waves and mist keep moving |
| Drag | Orbit the camera target, even while paused |
| Scroll | Move closer or further away |
| C | Reset the camera |
| R | Restart from the forest |
| P | Toggle rendered and presented frame rates and elapsed scene time in the title bar |
| F | Toggle full screen |
| Esc or Q | Quit |

Press 3 to see the camera dip toward the plunge pool. Press 6 to inspect the falls, 4 to return to the sunrise or R to start over. Press 5 to watch the heel lift and the toe plates move. Pause with Space to inspect a boot and drag to orbit it. Press 2 to jump to the helmet. A chapter jump resets the camera and settles the cape and hair into a pose for the new time. Full playback continuously integrates their motion. The orbit camera has no collision system and can pass through scenery.

## Build and run

From the samples/FirstLight directory on macOS with Apple Silicon, Xcode command-line tools and .NET 10 installed, run

```sh
bash build.sh
dotnet bin/Release/net10.0/FirstLight.dll
```

The project references Mantis.Game in this checkout. On the first build, Python 3 and curl fetch about 86 MiB of CC0 material maps into the ignored Textures directory and verify the SHA-256 hashes in maps.json. Run `python3 fetch_maps.py` to prepare them separately. The Cocoa window and Metal renderer are custom to this project. They are separate from the SDL and WebGL backends.

To build a standalone application, use the following commands. A first build can require access to NuGet for the Apple Silicon runtime pack.

```sh
bash package.sh
open "bin/First Light.app"
```

The default internal resolution is 1920 × 806. The optional arguments lite and ultra choose 1280 × 538 or 2560 × 1076. The window scales to the display. Rendering runs uncapped with Metal display sync disabled. The Mantis simulation runs at 60 Hz. Between ticks, the renderer evaluates the camera and skeleton at fractional times and interpolates the hair and cape before checking their contacts again. Actual presentation depends on the GPU, macOS compositor and display refresh rate.

## Water and spray

Water.cs seeds streams along the river edge and traces their ballistic arcs against the rock heights in Basin.cs. A ledge redirects part of the stream downslope and throws smaller droplets into the air. The pool mesh stores a blend of the nearby strike directions, distances and strengths. Metal uses those values to displace the water and carry foam toward the banks.

The water runs at 43.5% of the main clock. A full uninterrupted 35 m drop takes about 6.1 seconds on screen. Camera timing, walking, wind and lighting stay on the main clock. The Metal pass caps the length of each projected parcel and combines its depth, thickness, aeration and light with that of its neighbours. Sparse spray transmits the rock colour and dense jets become opaque.

Each rebound stores where its source crossed the lip and how long it took to reach the rock. A surge at the lip therefore drives a later burst of white water at impact. A pair of sine and cosine coefficients per pool vertex combines the delayed waves from nearby strikes, weighted by impact strength. Foam follows the rising crests. The spray volume stops at the water depth.

The water filter checks each neighbouring sample against the opaque depth at the destination pixel. A full-resolution ray test keeps distant spray behind the knight. The light shafts use a depth-aware filter with a full-resolution fallback for thin silhouettes. To check the cape hem, boots and hands against the bright falls, press 4 and let the shot hold.

The collision paths and mean impact field are computed once. This approximates steady discharge over fixed rocks. It does not solve pressure or conserve the volume in the pool. Overhangs share a top-down collision surface and small airborne drops can be visible when zoomed in.

## Verification

For a CPU-only check from this directory, run the following with .NET 10. The embedded geometry and height field suffice for this path.

```sh
dotnet build -c Release
dotnet bin/Release/net10.0/FirstLight.dll water
dotnet bin/Release/net10.0/FirstLight.dll verify
```

After building the Metal viewer, use the following checks.

```sh
dotnet bin/Release/net10.0/FirstLight.dll verify
dotnet bin/Release/net10.0/FirstLight.dll contacts
dotnet bin/Release/net10.0/FirstLight.dll motion
dotnet bin/Release/net10.0/FirstLight.dll bench
dotnet bin/Release/net10.0/FirstLight.dll profile once
```

- `water` checks finite trajectories, upstream travel times, splash return heights, impact power and the combined wave field.
- `verify` includes the water check and runs the full timeline twice, inserting extra fractional draws into one run to test that sampling leaves the simulation unchanged. It compares camera matrices, armour transforms and cloth and hair samples once per second. It checks the depth clearance of every cape triangle on every tick and continues for five seconds past the former endpoint to verify that the camera holds while the cloth and hair move.
- `contacts` tests separation between the convex hulls of selected armour parts throughout the sequence. Contacts.cs lists the pieces and bonded assemblies. It also checks that planted boots meet the trail and the scabbard stays above it. The test looks for a separating plane with a 0.45 mm margin. A failure means separation could not be proved. Cloth, mail, straps, decorative attachments and pieces within a bonded assembly can overlap at seams.
- `motion` reports knee flexion, hair tip and hem travel relative to the chest. It separates the walking and stationary portions of the shot.
- `bench` measures uncapped offscreen rendering for 120 frames per shot with a full simulation tick and a fractional draw per frame after warm-up. The sample at tick 635 uses the low boot camera. Tick 2220 measures the sunrise hold.
- `profile once` opens the live window for a 36-second profiling run. Omit `once` to keep the final shot running. It logs the presentation rate reported by Metal, frame submission rate and 95th percentile submission interval each second. Keep the window visible during profiling. The clock and renderer suspend when macOS reports that the window is fully obscured or minimised. GPU measurements require Metal access.

## Source guide

- Film.cs controls the Mantis game, camera paths, light, fixed clock and replay.
- Forest.cs places the forest, hanging vines, ferns, pollen, drifting leaves, flowers, fallen leaves, twigs, conifer branches, spray and an articulated flock. The shader animates leaf fall, gusts and wing motion.
- Gorge.cs builds the eroded escarpment, cliff-top forest, two-step cascade, eleven primary streams, stepped rock spurs, feeder rivers and plunge pool. Rock displacement comes from a scanned height map. Water.cs provides the falling jets, deflected streams, splash arcs and pool wave sources.
- Basin.cs projects the terrain onto a height field for water reflections. Plumes.cs derives a volume of spray density and light attenuation from the falling water and impact points. Metal adds drifting turbulence and integrates the spray along the view rays.
- Knight.cs brings the upper arms in under the shoulder shells and fits the cuirass around the padded armholes before building the collision hulls. The walking speed is 0.916 m/s at 81.6 steps per minute. Each boot rests on a fixed footprint for 52.2% of its cycle. The boot last has a separate heel, arched sole, stitched welt, leather cuff, buckle and four overlapping steel lames. The contact profile is sampled from the Sculta heel and outsole. Their lowest point determines ankle height at each pitch. Both foot placements limit the height of the pelvis so the knees keep a slight bend through weight transfer. The knee guards pivot between the thigh and shin. The last steps shorten on approach to the edge. The cape uses structural, shear, bend and extension constraints with Verlet integration. The wool uses reduced gust lift and drag, with a restoring force toward the back. The sword hangs closer to vertical to give the cloth room to drop. Hair has its own faster wind response. The 112 independent hair guides drive 672 strands. Each lock responds to local cape depth and the moving collar.
- Wear.cs deforms the plate meshes once on load. Position, normal and wear masks feed the material shader, including local hammer marks, blade scrapes, oxidised brass and edge polish.
- Collision.cs fits boxes around groups of triangles on each rigid part after the dents have been applied. Every tick it transforms them into the moving chest frame and finds the greatest depth over each cape triangle’s footprint. The solver maintains an 11 mm margin along that axis. This test covers the rigid parts against the cape. The soft scarf overlaps the sewn seam by design. The hair contact model is approximate. Contacts.cs independently tests the reshaped armour plates.
- Render.cs, Host.h and frame.mm drive the live window, per-pass visibility, simplified foliage outlines in the shadow pass, triple-buffered dynamic meshes, texture arrays, shadow map and Metal command submission.
- film.metal shades the scene using scanned materials and HDR environment reflections. Waxed hide, earth, stone, wool, metal and bark use independent material maps. Mail, gem highlights, foliage veins, embroidery and directional hair highlights are procedural. Mist and light shafts use ray marching. The waterfall uses the parcel and thickness passes described above. Water optics, foliage transmission and reflected scenery are approximations.
- Art/forge.py writes Sculta lofts, tubes and other solids. The 589 character and equipment parts have 353,020 triangles. The 18 environment meshes have 29,222 triangles before instancing. Sculta reported all 607 parts watertight. The character retains separate collision shapes while rigid parts sharing a joint and material are combined for rendering. Mantis generates the deformable surfaces, bird silhouettes, terrain and water. See CREDITS.md for texture provenance.

## Regenerate the Sculta assets

See the [Sculta sample workflow](../../docs/sculta.md#edit-a-sample-model) for the repository-wide checks. The GLBs ship in Assets and are embedded during the build. Sculta is only needed when changing the models. Running the generator with Python 3, Node and npm will replace both .sculta files and GLBs. It uses sculta-3d 0.4.7 by default. Set SCULTA to use a local CLI.

```sh
python3 Art/forge.py
bash build.sh
```

If editing the .sculta files by hand, export them directly to retain your changes.

```sh
npx --yes sculta-3d@0.4.7 eval Art/pilgrim.sculta --scene --strict --out Assets/pilgrim.glb
npx --yes sculta-3d@0.4.7 eval Art/wild.sculta --scene --strict --out Assets/wild.glb
bash build.sh
```
