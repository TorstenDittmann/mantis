# The Bridge Wakes

A rider crosses a rain-slick suspension bridge through the upper floors of a neon city, 108 metres above the street. A six-limbed machine claws its way up from below the west rail. The rider fires eight small rockets, tearing open the wing cases, forelegs, chest and cheeks. The machine stumbles, roars and charges along the service tracks. The bridge sheds hardware into the rider’s path. The rider turns the bike sideways over the broken road and ejects an implosion charge. The blades catch the charge. The mantis locks four hooks under the bridge and heaves against the pull. The piers give way one by one. Steel trusses and both shoulders of the road follow the mantis into the disk. The rider lands on the narrow strip that remains.

[![The rider approaching the suspension bridge](../../website/static/images/bridge/poster.webp)](../../website/README.md#the-bridge-wakes)

[Spanbreaker](../Spanbreaker) is a race across the same bridge. It compiles the source in this folder, so check it after an edit here with `dotnet run tests/spanbreaker-smoke.cs`.

Open `/bridge-wakes.html` on the [built site](../../website/README.md#the-bridge-wakes). Choose **Play with sound** or **Play muted**. The 75-second film includes lightning flashes. Space pauses or resumes when focus is outside a button, and M toggles sound. Moving the pointer or using the keyboard reveals the controls. A hidden tab suspends playback. The last frame stays on screen until you replay or open **How we made it**.

## The four beats

[Game.cs](Game.cs) owns the replay and [Stunt.cs](Stunt.cs) the ride and the 21 shots. The clock advances at 60 ticks per second. Each listed tick starts a new shot. The final state is tick 4500.

| Film time | Cut ticks | Action and cues |
| --- | --- | --- |
| 0–15 s | 0, 300, 600 | Rear wheel, visor and profile. The rider passes traffic and accelerates from 109 to 151 km/h. The rotor turns against a fixed caliper. Spray follows the tire and the engine shifts up. |
| 15–30.3 s | 900, 1320, 1470, 1646, 1775 | Cross under the five-car train, pass a van and sedan, rise above the deck, then look up from below. The first hook bites at 1509, the second at 1551. The outer feet take the two flexing brackets at 1597 and 1644. The four walking feet take the rails one at a time at 1665, 1701, 1744 and 1785. |
| 30.3–55.61 s | 1818, 2142, 2274, 2421, 2538, 2872, 2951, 3059, 3183, 3246 | One camera follows all eight rockets from the opening pods to the mantis. Eight launches from 1836 to 1899 lead to impacts from 1980 to 2093. Two feet catch at 2028 and 2112. The intake spins up at 2124 and the roar starts at 2175. Running steps strain two hangers. The winch drum and sign fall at 2577 and 2735. The blades split the deck at 2904 and snag the brace at 3024. The rider evades at 2667, 2830 and 3164. |
| 55.61–75 s | 3337, 4008, 4260 | The camera follows the leap at 3420. The tail unlocks at 3435 and ejects the charge at 3492. Both tips catch it at 3606. The camera swings out over the city as the field opens at 3654. The mantis crouches at 3716 and pushes back at 3732. Its last anchor gives at 3777. The machine and the torn sections disappear together by 3822. A pressure wave crosses the empty span at 3864. The lens tucks under the front as the fork compresses at 3932. The last two shots follow the escape. |

## Art and simulation

* [Bike.cs](Art/Bike.cs) fits the bike to its 1.445 m wheelbase. The brakes, rims and fork have separate transforms. A hollow exhaust has brushed bands, a recessed baffle and a refractive plume that flares on the motor's shift cues.
* [Racer.cs](Art/Racer.cs) bends the standing suit into a riding pose. A two-link elbow solve connects each rotating shoulder to a grip. The sleeves blend across the joints while the hips turn around the seat and the boots stay on the pegs. The helmet, shoulder plates and rigid gauntlets move on independent mounts. The weights are specific to this suit.
* [Bridge.cs](Art/Bridge.cs) and [Foundry.cs](Art/Foundry.cs) build the deck, bracing and mechanical parts. [Stage.cs](Stage.cs) places the lights, reuses cable and road instances and skips detailed bike geometry in distant shots.
* [Anatomy.cs](Anatomy.cs) and [Colossus.cs](Art/Colossus.cs) put two grasping forelegs at the raised end of a long prothorax. The spined femur closes against the shorter tibia. A five-segment foot ends in paired hooks. Four walking legs support the body behind the forelegs. The wing cases fold along the eight-segment abdomen. The triangular head carries two faceted eyes, mobile antennae and mandibles. See [Brannoch et al. on praying mantis morphology](https://pmc.ncbi.nlm.nih.gov/articles/PMC5673847/) for the reference anatomy. The machine's scale, intake rotor and sliding rams serve the stunt.
* [Tracking.cs](Tracking.cs) shifts the weight between planted feet. The head leads, the chest rolls, then the forelegs, wing cases, abdomen and antennae follow. The optical axis turns towards the animated [helmet](Art/Racer.cs). The initial search, recoil during the roar and limits while the bike passes under the head are intentional. [Research on mantis peering](https://pmc.ncbi.nlm.nih.gov/articles/PMC6835859/) informed the lateral motion and head compensation.
* [City.cs](Art/City.cs) builds six districts across the route. The bridge runs about three quarters of the way up the nearer residential towers. Lower streets, rail lines and skybridges cross at different heights. The far ends disappear into tunnels. Covered markets and cylindrical towers mark the two sides of the route. [rooms.glsl](Art/rooms.glsl) projects the viewing ray into individual rooms behind modelled sills, galleries and air conditioners. The atlas supplies only markets and machinery. Vents emit coloured steam and the deck catches light from the surrounding buildings.
* [Interchange.cs](Art/Interchange.cs) uses two circular tracks for the approach and departure. The train follows the tangent between its bogies. Its arrival times use the same simulation clock as the bike. Under the deck, piers carry maintenance balconies and tie the foot tracks into the lower roads.
* The city groups whole primitives by material, block and side of the road. The camera tests the actual extents of each group with a margin for jitter. This keeps hidden districts out of the depth, colour and velocity passes. The lift bay lies beyond the far plane for the opening shots, so the engine draws its suspension cables and leaves the creature and its debris until the first low shot.
* The scream at 36.25 seconds sends a single power surge along the [roof lights](Art/grid.glsl). Nearby windows, apartments and signs lose power and recover in stages. Red navigation lamps and vehicle lights stay on.
* [Traffic.cs](Art/Traffic.cs) schedules 27 vehicles on the bridge, two parallel trains, an aerial lane and 360 instanced cars on four secondary lanes. Cars brake as the deck opens. [Stunt.cs](Stunt.cs) integrates the bike’s acceleration to a peak of 42.2 m/s. Each lane change joins the previous one with continuous velocity, acceleration and jerk. The bike stays banked through a reversal. The direction of travel sets the steering angle and lateral acceleration sets the lean. The rider counters with a head turn. The cars follow directed paths. The reported clearance uses conservative plan-view bounds.
* [Hunt.cs](Hunt.cs) plants two feet against the piers, then hands their support to the outer pair as the hooks take the load. The hip rolls and eight abdominal links follow at different delays. Once on the bridge, the machine moves 144 m. The four feet take six strides each. A middle leg reaches first and the hind leg on the same side follows a quarter second later. The opposite side repeats the sequence half a cycle later. Each planted foot holds its world position. [Reaction.cs](Reaction.cs) offsets the two recovery steps, shifts weight onto the new footholds and compresses the body after each landing. Red optics signal the transition to a lower, faster run.
* [Supports.cs](Supports.cs) sends a buckle along the cables from each overloaded rail. Two hangers tear, leaving their cables swinging. The loose drum and direction board follow ballistic arcs, bounce and skid. Their trajectories and the rider’s lane changes share the replay clock.
* [Damage.cs](Damage.cs) ties the two hooks, four boarding steps, two catches and 24 running steps to the track. By the end, 90 panels have torn loose or bent away from their supports. Damage stays in place when the camera cuts.
* [Salvo.cs](Salvo.cs) animates a pair of four-port launchers that open on stays beside the front fairing. Each rocket leaves its own port and converges on the surface of a moving plate. The camera sweeps behind the motorcycle, climbs past the suspension cables, follows the lead rocket across the city and arcs around the mantis through all eight hits. Smoke, sparks, hot fragments, local lighting and expanding volumes shaded by [fireball.glsl](Art/fireball.glsl) follow the impact ticks.
* [Armor.cs](Armor.cs) resolves the eight target transforms at the scheduled impact times. Each cover and its two side pieces inherit some of the velocity of the joint, tumble and fall under gravity. Fans and sliding rods keep their original mounts. [Afterburn.cs](Afterburn.cs) samples each damaged joint at the emission time. Sparks travel under gravity and [smoke](Art/soot.glsl) hangs in the wake. These releases are specific to the eight hits in this sequence.
* [Collapse.cs](Art/Collapse.cs) splits the deck into 38 uneven pieces with broken rails, concrete edges and exposed rebar. Distance to the claw, local delays and a fixed random seed set the order of failure. Five fragments stay hinged at the ends. The brace stays mounted until the blade hits at 50.4 s. A timed impulse puts the brace on a ballistic arc, followed by two damped bounces. A timed lane change takes the rider past it. This is a staged fracture with individual trajectories.
* [Ejector.cs](Ejector.cs) anchors two opening clamps and a 192 mm ram to the rear fairing. [Implosion.cs](Implosion.cs) carries the charge from the end of the stroke to the moving blades. It holds for 0.8 seconds. The projected world position and apparent size drive the disk and returning wave in [negative.glsl](Art/negative.glsl). Rain, 588 filaments and 144 metal fragments spiral in through the same point.
* [Singularity.cs](Singularity.cs) drives the counterpull and turn from the thorax. Each foot and the piece of steel underneath it share one rigid transform. [Colossus.cs](Art/Colossus.cs) closes the opposing hooks and solves the two links of each leg from hip to ankle. The eight abdominal segments keep their 4.02 m length as the body rolls into the disk.
* Five [hinged panels](Art/Collapse.cs) tear free before the four anchors fail in sequence. Two 12 m sections take the bearings and the stays snap back. The two 24 m trusses carry the [track](Damage.cs), guardrails, lamps and broken pier heads. Three matching meshes form the first 20 m of the [landing](Art/Bridge.cs). The middle strip stays put when the outside strips break away.
* The turn, rising slabs, cable releases and claw strikes are choreographed. During the jump, integrate the slow-motion clock first, then evaluate gravity at 9.81 m/s². The launch speed is 19.2 m/s horizontally. A 2.7 m rise gives the rider enough height to cross the 26 m break. An underdamped spring compresses the chassis at contact while the wheel hubs stay on the deck. The clearance metric bounds the two tips in plan view. This is a directed stunt with an analytical flight path and a simplified suspension.
* Seeded particles, screen-space reflections in selected road shots, a procedural HDR environment, depth of field, fog, wetness and contact shadows shape the image. The custom shaders in [Art](Art) handle cloud cover, lightning, lit windows, puddles, steam and the final grade. The optional breakdown pairs the original camera with its roughness, reflections, direct lighting or normal pass. Six chapters show the shots in order at `?making=1`. Opening the breakdown from the ending adds the current run’s frame times.
* The asphalt catches puddles and ripples. Wind carries 5,600 streaks through the scene. [Stage.cs](Stage.cs) packs those in view into one draw, allowing for streak tips at the frame edges. Drop lengths follow the shutter and apparent motion. The roar sends an amber ripple through the rain. The blue charge pulls the streaks in before the returning wave throws them out. Fine drops on the lens and tire spray add depth.
* A short directional blur affects the edges of the frame at speed. The darker sky and reduced fill leave the running lights and the hot exhaust prominent. Early tracking shots move the render origin at cuts to keep the rider close to numerical zero. Replay coordinates stay on the original road. Tracked views lock the projection jitter and move the shadow grid with the chassis. Temporal accumulation and motion vectors remain active. The rim emitters are attached to the axles, and the rotating parts have a short shutter.
* [RoadLitter.cs](RoadLitter.cs) places crumpled cans, cartons, fragments, wrappers and paper in seeded strips of road. The wind and the motorcycle wake lift loose sheets while heavier debris stays low.
* [Sound.cs](Sound.cs) mixes an original score, motorcycle recordings, wet pavement, weather, rocket launches, individual detonations, steel, rubble and the roar. Electrical arcing joins the mix after the first hit. Camera distance, shifts and the airborne interval change the balance. The premiere activates its audio context on the initial gesture. The host connects the Mantis mixer to that context through an AudioWorklet.

## Sound assets

The 28 stereo Ogg files under `Assets/Audio` ship with the game. Run `dotnet run samples/BridgeWakes/Art/SoundDesign.cs -c Release -- --gravity` to print just the two synthesized charge cues with FFmpeg. The project embeds them alongside the prepared graphics. Regenerating the visual manifest leaves the sound mix intact. To edit the mix, put the 17 high-quality MP3 previews in one directory using the input names in [CREDITS.md](CREDITS.md). With FFmpeg and libvorbis on the path, run the following from the repository root.

```sh
dotnet run samples/BridgeWakes/Art/SoundDesign.cs -c Release -- /path/to/recordings
```

Add `--bike` after the input directory to regenerate just the motor loop from `ninja.mp3` and `hornet.mp3`. The motor loop is tuned to 12,000 RPM. [Sound.cs](Sound.cs) drives the pitch from the throttle, bank and six gear changes. Upshifts briefly cut ignition on the same loop. A throttle blip matches engine speed on the downshift. Each shift also drives the rider’s shoulders and both exhaust flares.

## Reviewing the shots

| Tick | Look for |
| --- | --- |
| 7 and 80 | Tread, chain adjuster, the blue and bronze rings around the two orange bores |
| 260 | The first upshift briefly lights both exhausts |
| 310 and 399 | Visor glass, droplets, sleeve patches, finger plates and the moving shoulder joint |
| 700 and 775 | Fairing graphics, foot contact and changing reflections along the pipe |
| 980 and 1007 | Five train cars turning over the lane as the rider passes a taxi |
| 1048 | Loose receipts and a wrapper in the rider’s wake |
| 1153 and 1163 | The first gap between the van and silver sedan, wet taillight reflections and the counterlean |
| 1399 | Stacked roads below the suspension cables, lit towers and elevated transit |
| 1509 and 1551 | Both forelegs catch the outside rail and tear it loose |
| 1597, 1644 and 1692 | The rear feet load the steel brackets, then the abdomen sweeps up and across the rail |
| 1775 and 1817 | The head sweeps across the skyline and settles on the rider |
| 1840 and 1944 | Ignition beside the fairing and the lead rocket crossing the city |
| 1980, 1991, 2012, 2024 | Wing case, foreleg, thorax and cheek on one side |
| 2049, 2059, 2081, 2093 | Cheek, thorax, foreleg and wing case on the other side |
| 2028, 2112 and 2136 | Rear and front recovery steps, exposed pistons and fan, dimming optics |
| 2170 and 2198 | Throat rotor, open mandibles and pressure front in the rain |
| 2216 and 2328 | The power surge crosses the skyline and nearby office lights fail |
| 2330, 2360 and 2495 | Smoke streaming behind the lowered body and sparks at each footfall |
| 2577 and 2735 | Two supports fail in succession, leaving loose cables |
| 2666 and 2829 | First the rolling drum, then the broken direction board coming past the other side |
| 2904 and 2938 | The first strike punches through the deck and buckles the near lane |
| 3024 and 3164 | The trailing blade snags the brace and sends it spinning. The rider banks around it. |
| 3223 and 3334 | Follow the bike from behind, then watch the head tilt as the rider reaches the ramp |
| 3435, 3492, 3506, 3595 and 3606 | Tail release, closest approach and both blades catching the charge |
| 3654, 3684, 3687 and 3696 | The camera clears the near leg and the first slabs begin to lift |
| 3710, 3716, 3724, 3732, 3736 and 3747 | The legs brace and push back as the two front supports fail in sequence |
| 3760, 3768, 3776, 3777, 3786, 3792, 3798, 3800 and 3806 | The far rear truss lifts. The remaining foot wrenches the near shoulder out of the road. |
| 3816, 3822, 3834, 3852, 3864, 3876 and 3896 | The mantis vanishes, the field fills the frame and a blue wave passes over the four remaining piers |
| 3932 and 3960 | Touchdown and fork rebound |
| 4320 and 4420 | The crane clears the lamp posts between the covered market and the circular tower |
| 4499 | A second train crossing the approach to the tunnel |

The source GLBs in [Art](Art) include the custom texture sets. See [credits and redistribution](CREDITS.md) for the unmodified originals. For the bike, the import baked the node transforms, decoded the compressed geometry and converted the Basis maps to JPEG before preparing the Mantis mip chains. The brushed metal swatch accompanies the body in the same GLB. The sleeve patch, visor display and number panels use secondary coordinates from the model in its resting pose. Droplets stay on the shell. Standing water and expanding ripples are confined to [the deck](Art/deck.glsl). The camera cut ID resets temporal history.

Run `dotnet run samples/BridgeWakes/Art/Extract.cs` only to reselect the three First Light scans in finishes.glb. The standard prepare command reads all six GLBs and the [overhead gantry](Art/gantry.sculta). Prepared assets are included. Rebuilding the gantry uses the [pinned Sculta compiler](../../docs/sculta.md).

## Reproduce

Use the [repository setup](../../AGENTS.md#first-run) with .NET 11. Run these commands at the repository root. Choose a fresh filename for each trace or capture.

```sh
dotnet build -c Release
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
sample=samples/BridgeWakes
bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts
export MANTIS_SCULTA="$PWD/tools/sculta/node_modules/sculta-3d/bin/sculta.mjs"
dotnet "$cli" prepare --project "$sample" --target web
dotnet "$cli" prepare --project "$sample" --target web --check
dotnet "$cli" check --project "$sample"
dotnet "$cli" run --project "$sample" --verify --expect-complete --save bridge.json
dotnet run tests/bridge-wakes.cs
dotnet run tests/bridge-history.cs -c Release
dotnet "$cli" audit --project "$sample" --tick 3610 --width 1920 --height 1080
dotnet "$cli" capture --project "$sample" --tick 3610 --width 1440 --height 810 --quality standard --out escape.png
```

The CPU regression compares event order across two runs and samples the rendered jump at 30 and 120 Hz. It verifies the peak speed, bank in both directions, city visibility, train speed and articulation, traffic and brace clearance, foot placement throughout the climb, persistent damage, the four planted feet, limb lengths, jaw clearance, three dodges, brace contact, helmet tracking, individual rocket hits, plate separation and moving drives, weight transfer, drifting smoke, sparks, staged fractures, rain, moving litter, stereo cues and mixer drops, wheelbase, elbow and grip joints, launch, charge alignment and separation, framing of the whole mantis, the fixed lengths of the abdominal links, the counterpull, all four grips, the departing road shoulders, falling and rising slabs, the bearing releases, the four surviving piers, landing, fork travel, camera framing and clearance from both blade tips. The separate GPU test in [bridge-history.cs](../../tests/bridge-history.cs) holds the simulation at four ticks and checks five image regions for brightness changes after temporal warmup. The browser test compares the exported state with an independent CPU replay at 126 points, including gear changes, the helmet, the bracket handoff, climb, launches, detonations, recovery steps, roar, charge, both hanger failures, three dodges, midair turn, landing and final hold. Use the [website instructions](../../website/README.md#the-bridge-wakes) to exercise the actual page.

## Measuring playback

The page requests Standard quality, a 16.67 ms budget and 75–100% internal resolution. The canvas follows the view and device pixel ratio up to 1920 × 1080. On the full canvas, 75% means 1440 × 810. A bounded queue allows at most three submitted frames on hardware. The premiere also measures the total elapsed time every 15 frames. When repeated missed refreshes push the mean more than 9.5% over budget but leave the median near 16.67 ms, it lowers the maximum scale by 10 or 15 percentage points. Sixteen consecutive on-time windows let it raise the ceiling five points. The engine can still adapt below that ceiling down to the agreed floor. The poster covers initial pipeline creation and warmup. Audio is detached for that step.

Use `?taa=off` on the premiere to disable temporal anti-aliasing. The Standard browser preset already uses one sample per pixel. The separate `?fx=fast` option skips depth of field, motion blur and screen-space reflections, and uses four fog steps instead of eight. Neither changes the resolution policy. Use `?scale=1` for a fixed full-size render. These switches are opt-in.

At 60 Hz, measure all 75 seconds and each of the four beats independently. The target allows up to 1% missed draws in each interval and a longest gap of 50 ms. The graph and test report submissions. Neither measures display scanout. The verification runs exclude loading, have no manual pauses, and use a separate profiling run to check the actual internal target sizes. The smoke test alone accelerates the test clock for repeatable pose checks. It cannot qualify frame rate.
