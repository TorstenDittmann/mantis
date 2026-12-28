# Redline Rally

Three point-to-point rally time trials. Timber Pass runs on gravel, Frost Lake has lower grip, and Copper Ridge links tighter corners through autumn woods. The local profile stores the fastest finish for each car on each stage. The replay uses ordinary steering and throttle inputs on Timber Pass.

## Play

Use a WebGPU-capable browser with hardware acceleration. Serve the web export over HTTPS or localhost, with .wasm files mapped to application/wasm. The browser downloads about 53 MB. The body paint and carbon twill albedo maps are 4096 × 4096 in both builds. Secondary finish maps use Mantis’s 1024 web preset. The two large maps alone require about 171 MiB of GPU memory including mipmaps. Use landscape orientation with touch controls.

| Input | Action |
| --- | --- |
| A / D or left / right | Select a stage, then steer |
| V | Switch between the Lynx RS hatchback and Kestrel GT coupe before starting |
| W or up | Start the countdown, accelerate |
| S or down | Brake, hold at a stop to reverse |
| Space | Handbrake |
| C | Toggle cockpit and chase |
| F | Cycle chase, wide chase, roof, bonnet, bumper, cockpit, orbit |
| R | Return to the road with a three-second penalty |
| X | Return to stage selection during a run |

Lower numbers in the pace notes indicate tighter turns. The clock starts on GO. Red and graphite arches mark the splits and finish. Use R to recover if you get stuck. The Kestrel has stiffer springs and a different power curve. From chase view, press C then F for an orbit around the car. In cockpit view the wheel follows steering input, the dashboard shows speed and gear, and the mirror renders the road behind you.

## Driving model

At 180 Hz, four spring and damper assemblies follow the surface under each wheel. Load transfer, anti-roll bars and bump stops affect the loads available at each tire. Brake bias, the handbrake, throttle smoothing and front/rear torque distribution determine longitudinal demand. Braking and cornering share the available grip. The body pitches and rolls with suspension travel.

Grip falls as each tire moves across the shoulder. A speed-dependent delay builds lateral tire force. The steering has a small countersteering assist that fades under the handbrake. Stage times from the earlier handling model may differ.

The chassis carries the car's overall motion. A 45-node, 232-beam structure moves relative to that chassis, with weaker front and rear crush zones. Impacts excite damped springs at 540 Hz. Beams stretch, compress and acquire permanent changes in length past their yield threshold. The resulting node positions drive both the collision envelope and the rendered panels. Roof, wheel and side contacts can tip the car, stop it on the roof or let it land on its wheels. R preserves damage. X starts a new selection.

This is a reduced vehicle simulation. Pitch is limited during a tumble. Individual panels cannot tear off, the wheels remain attached, and there is no detailed material fracture or occupant simulation. The cockpit uses a separate close-up mesh. Exterior deformation does not bend the cockpit instruments.

For the crash replay, run these commands from the repository root after building the CLI.

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Redline --replay samples/Redline/Replays/rollover-inputs.json --until 610 --verify --save run.json
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll capture --project samples/Redline --from run.json --tick 456 --out rollover.png
```

## Build

From a Mantis checkout with .NET 11, use a fresh output directory for each export.

```sh
dotnet build -c Release
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
dotnet "$cli" export web --project samples/Redline --player --no-aot --out artifacts/redline-web
dotnet "$cli" play --project samples/Redline
dotnet run tests/examples-smoke.cs -- Redline
```

The Lynx RS and Kestrel GT bodies and shared wheels are original Sculta models. Source and GLBs are included under the Mantis MIT license. The desktop build bakes 4K finishes. Browser builds keep both 4096 × 2048 body wraps, clearcoat flake and cockpit twill at source resolution. Secondary finishes use the web preset. Rebuild the wraps from the repository root with `dotnet run tools/redline-wrap.cs` on Linux with librsvg, Cairo, DejaVu Sans and ImageMagick. Run `python3 samples/Redline/Art/textures.py` with NumPy and Pillow to regenerate the two dedicated 4K albedo maps. See [asset credits](ASSETS.md) for the CC0 forest and surface scans and the [SIL Open Font License](Assets/fonts/OFL.txt) for Chakra Petch Bold Italic.

Follow the [Sculta setup](../../docs/sculta.md), then run `dotnet run tools/sample_models.cs -- --project Redline --write` from the repository root to rebuild the models.

## Timber Pass surfaces

From a full Mantis checkout, run `dotnet run tools/redline-road.cs` with ImageMagick 7 installed to regenerate the two forest road maps. The generator uses the Redline and Touchdown source scans. The included maps are ready to play. The texture covers a 9.1 m section, with UV variation along the course. Tyre impressions in the texture are static. The vehicle adds its own separate skid marks as it slides.

The driving-view example uses the included chase-inputs.json. Run the following from the checkout root with the CLI variable above.

```sh
dotnet "$cli" run --project samples/Redline --replay samples/Redline/Replays/chase-inputs.json --until 385 --save chase.json
dotnet "$cli" capture --project samples/Redline --from chase.json --tick 385 --out chase.png
```

## Reflections and weather

The exterior cameras use 64-pixel cube faces along the road at 32 m intervals, with a fade toward the cell boundary. The stage selector uses a 128-pixel probe. Close vegetation and vehicle geometry are excluded from these captures. An on-screen reflection pass adds nearby detail. Shadow tiles and static strip transforms are reused as the car moves.

Wheel slip, shoulder travel, stage surface and grounded distance affect the `soiling` value in the replay state. This controls a transparent layer on the body that follows the deforming panels. Snow and gravel use different pigments. The pattern is a precomputed mask. Individual stones do not deposit paint-sized marks.

Choose Copper Ridge with A from the opening screen, then press C for the rain view. Each droplet has a deterministic arrival and a blade crossing time for its place on the windscreen. The included `samples/Redline/Replays/rain-inputs.json` demonstrates the wipers while stationary. Use tick 297 for a capture. For the forest bend, use the standard demo at tick 3550.
