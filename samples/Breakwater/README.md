# Breakwater

Sneak into a lighthouse harbor, steal a radio case and get back to your boat. The patrols accelerate when you take the case. Three hits end the raid.

[![Breakwater harbor at night](../../docs/breakwater.png)](https://learned-wave-d548.yeet.page/breakwater-73ba5aa9/index.html?view=3d)

[Play in the browser](https://learned-wave-d548.yeet.page/breakwater-73ba5aa9/index.html?view=3d) · [Inspect the pulse](https://learned-wave-d548.yeet.page/breakwater-73ba5aa9/index.html?view=3d&tick=193)

Run from the engine root with the [Mantis CLI](../../README.md#use-the-cli).

```sh
mantis play --project samples/Breakwater
mantis run --project samples/Breakwater --verify --expect-complete --expect mission.extracted=true --save raid.json
mantis inspect raid.json barricade --tick 102
mantis step --from raid.json --tick 102 --by 19
mantis capture --project samples/Breakwater --from raid.json --tick 127 --out breach.png
mantis benchmark --project samples/Breakwater --headless
mantis export web --project samples/Breakwater --out artifacts/harbor
```

## Play

- Move one tile per key press with WASD or the arrow keys. The white diver starts at the cyan extraction pad. V switches between the overhead tactical view and the orbit camera. Q and E rotate the 3D camera.
- Watch the red sight lines. A guard needs 35 consecutive ticks of sight to fire. Get behind cover, cross quickly or stun the guard. You have 80 ticks of protection after a hit.
- Press Space beside the striped barricade to blast a shortcut. Near the yellow case, Space takes the intel. Return to the cyan pad to extract.
- Elsewhere, Space pulses all guards within three steps, measured along the two grid axes. The stun lasts 135 ticks and the pulse recharges in 180 ticks. It works through cover.
- R restarts. On desktop, P plays the authored route. In the browser, use **Watch replay**, then **Take control** to change the outcome.

## How it works

[Game.cs](Game.cs) runs four patrols, sight tests, timed damage and the objective at 60 ticks per second. The seed changes patrol timing. At seed 0 the scripted route hits the barricade at 102, breaches it at 121, stuns two guards at 178, takes the case at 387 and extracts with one heart at 729. A [behavior tree](../../docs/ai.md) picks whether a guard recovers, takes aim or walks its beat, and `decision` in its state says why. Inspect the player, mission, barricade, sentry, warden, watchman or courier by name.

[Environment.cs](Environment.cs) builds the harbor from the collision grid and a [palette of models and colors](Assets/manifest.json). [Actors.cs](Actors.cs) renders the patrols, sight lines, breach debris and HUD. The camera and effects never advance the simulation. [Audio.cs](Audio.cs) maps events to cached effects.

For a regression exercise, reduce the pulse radius in Game.cs, rerun into a different trace and compare. Capture the old game **before** editing. A changed simulation will reject an incompatible trace when asked to play or render it.

## Harbor art

The [Sculta sources](Art) and their compiled GLBs are original Mantis artwork under the [MIT license](../../LICENSE). Follow the [Sculta guide](../../docs/sculta.md) to edit them. Normal builds use the checked-in GLBs. Each [quay lantern](Art/lantern.sculta) fits four brass ribs and a chimney over the original octagonal [OBJ roof](Assets/lantern-cap.obj). The lamp position sets the center of its glow on both the stone walls and the lower wooden docks.

One tile spans one metre. Each [warehouse](Art/warehouse.sculta) and its [shingles](Art/shingles.sculta) cover a two-by-two block. The [diver](Art/diver.sculta) uses the same mesh for the player and patrols. Moving boots, gloves and visor lights remain separate so they can follow the stride and stun timers. Switch to the overhead camera to check the sight lines after changing a roof or helmet.
