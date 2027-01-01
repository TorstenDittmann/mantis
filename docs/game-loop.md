# Own the main loop

[Projects](projects.md) · [Bindings](bindings.md) · [Hot reload](hot-reload.md) · [Render profiling](render-profiling.md) · [Picket sample](../samples/Picket)

A game that already has its own simulation, input model and netcode can use Mantis for the window, input devices and rendering without going through `Game` and `CommandGame`. The game is an ordinary executable that references `Mantis.Native`. It runs the loop, decides what a tick means and sends whatever it likes over the network. Mantis gives it raw platform events, a fixed-rate clock with a blend for interpolation, an action map with any number of remappable actions, and, on request, frame captures, frame profiling and asset hot reload.

Use this route when the simulation must stay engine-independent, for example when it also runs on a dedicated server or inside client prediction. A game that fits `CommandGame` keeps the generated hosts, replays, `mantis run` and MCP for free. This route trades those for control: the game records and replays its own commands.

## The loop

```csharp
using Mantis.Game;
using Mantis.Native;

var options = LoopOptions.Parse(args, out var rest, new LoopOptions { Title = "Yard", TicksPerSecond = 60 });
using var host = new LoopHost(options);
var input = new ActionInput(MyControls.Default);
var frame = new ActionFrame(input.Map.Actions.Count);
host.Window?.RelativeMouse = true;

while (host.Running)
{
    int ticks = host.BeginFrame();          // pump events, apply reloads, advance the clock
    foreach (var e in host.Events)          // raw keyboard, text, mouse, gamepad, focus and quit events
        input.Apply(e);
    for (int i = 0; i < ticks; i++)
    {
        input.Sample(frame);                // what the actions did during this tick
        mySim.Step(MyCommand.From(frame));  // the game's own command and simulation
    }
    host.Present(myView.Draw(mySim, host.Blend));
}
Console.WriteLine(host.Report());
```

`BeginFrame` collects every platform event since the previous frame, in order, including `Quit`, `CloseRequested`, focus changes and gamepad hot-plugs. It resizes the render targets before returning, opens new gamepads and returns how many fixed ticks the wall clock owes. After a stall it returns at most `MaxCatchUpTicks` (8 by default) and counts the rest in `DroppedTicks`. `Blend` is how far the clock has moved past the last tick, from 0 to 1: draw the scene that far from the previous tick's presentation state, as [every `Game`](projects.md#smooth-motion-on-fast-displays) does. `Present` draws a `Scene` and presents it.

`host.Renderer` is the `NativeHost`, so its settings and statistics, such as `Width`, `Driver`, `DrawCalls` and `CullInstances`, are available. `host.Window` is the `Mantis.Platform.Window`, or null offscreen. Set `RelativeMouse` for mouse look and `TextInput` while a text field has focus. `host.Audio` plays sound, as described [below](#sound-and-rumble). Use the loop on the main thread, which macOS requires for windows.

## Actions

`ActionMap` holds the game's actions and the physical controls bound to them. There is no fixed button set: define as many as the game needs (up to 256). Button actions are pressed and released. Axis actions read a signed amount.

```csharp
var map = new ActionMap(
    [new("moveY", ActionKind.Axis), new("lookX", ActionKind.Axis), new("fire"), new("selectWeapon"), new("zeroing")],
    [
        new("KeyW", "moveY"), new("KeyS", "moveY", Scale: -1), new("PadLeftY", "moveY", Scale: -1),
        new("MouseX", "lookX", Scale: .0025f), new("PadRightX", "lookX", Scale: .05f),
        new("Mouse0", "fire"), new("PadRightTrigger", "fire"),
        new("Digit1", "selectWeapon", 1), new("Digit2", "selectWeapon", 2),
        new("PageUp", "zeroing", 100), new("PageDown", "zeroing", -100),
    ]);
```

Controls are named like the browser's `KeyboardEvent.code`, so they stay on the same physical keys on every layout: `KeyW`, `Digit1`, `ShiftLeft`, `ArrowUp`, `Space`. Mouse buttons are `Mouse0` (left) to `Mouse4` (forward), movement is `MouseX` and `MouseY` in pixels and the wheel is `WheelX` and `WheelY` in steps. Gamepads use `PadSouth`, `PadDPadUp`, `PadLeftShoulder` and so on, and the axes `PadLeftX`, `PadLeftY`, `PadRightX`, `PadRightY` (−1 to 1, up and left negative) and `PadLeftTrigger`, `PadRightTrigger` (0 to 1). `NativeControls.KeyName` and its siblings give the names of platform input.

A binding's `Scale` multiplies the control's value into an axis, so two keys can drive one axis in opposite directions. A button binding's `Payload` is reported each time that control goes down, so one action can carry a weapon slot, a zeroing step or an emote number. A trigger counts as a pressed button at 0.5 and above (`ButtonThreshold`). A wheel step bound to a button taps it, pressed and released in the same tick, in the direction of the binding's scale.

`ActionInput` turns control changes into per-tick frames. `input.Apply(e)` feeds a platform event: key repeats are ignored, losing focus releases every control and removing a gamepad releases the pad controls. A host without platform events, such as a test or a server bot, calls `Set` for absolute controls and `Add` for relative ones. `Sample` fills an `ActionFrame`:

| Read | Meaning |
| --- | --- |
| `Held(a)` | Any control of the button is down at the end of the tick |
| `Pressed(a)`, `Released(a)` | The button went down or up during the tick. A tap between two samples sets both. |
| `Axis(a)` | Absolute controls give their current value, relative controls the movement since the last sample. A held button reads 1. |
| `Triggers` | `(action, payload)` for each press of a payload binding, in order |

Sticks lose a dead zone of 0.18 (`StickDeadZone`) and are rescaled to start at zero. `ActionInput` never reads a clock, so the same sequence of events gives the same frames headless and in a window. Build the game's own command from the frame, quantised and encoded however its netcode wants. [Picket](../samples/Picket/Controls.cs) packs 31 buttons into two bit masks and the payloads into a short list.

### Consume actions in a menu

Let the menu read the raw frame first. Keep an `InputContext` and a second `ActionFrame`, both sized to the action count. Each tick call `context.Filter(raw, gameplay, menuOpen ? [map.IndexOf("fire")] : [])`, then build the game command from `gameplay`. A consumed button stays hidden through release, including payloads. Once the menu closes, releasing and pressing again between two samples sends the new press and its payloads to the game. A wheel tap on the same action leaves the old hold blocked until the last held binding goes up. Chain additional contexts in priority order using a separate frame for each. Reset the context after replacing a map.

### Tap or hold a button

Keep one [`TapHold`](../src/Mantis.Game/TapHold.cs) per player and button. Advance it once per simulation tick after sampling the frame. For a weapon with a quick shot and a charged shot, an 18-tick hold takes 0.3 seconds at 60 Hz.

```csharp
// When setting up the controls
var charge = new TapHold(holdTicks: 18);
int fire = map.IndexOf("fire");

// Each tick, while building the player's command
var gesture = charge.Advance(frame, fire);
bool quickShot = (gesture & ButtonGesture.Tap) != 0;
bool chargedShot = (gesture & ButtonGesture.HoldReleased) != 0;
bool startChargeEffect = (gesture & ButtonGesture.HoldStarted) != 0;
```

The first tick down counts. Releasing early, even between samples, gives a tap. At the threshold `HoldStarted` fires once, `HeldTicks` stops increasing and `Holding` stays true until release. A release and another press can share a tick, so test the flags separately. Copy the value when checkpointing input state. Reset it when replacing the map or cancelling a gesture. If focus loss should cancel a shot, discard that frame's button edges too.

### Remap and save

`map.Remap("KeyW", "KeyI")` moves every binding of a control to another control of the same device. A control that is already bound is refused unless `swap: true` exchanges the two. `Bind` and `Unbind` add and remove bindings. Replacing `input.Map` releases every action, so no press survives a remap. `map.ToJson()` saves only the bindings. `ActionMap.Parse(json, defaults)` restores them for the game's current actions and refuses a file that names an action the game no longer has, so a stale file falls back to the defaults as a whole. Store the file where the game keeps its settings.

## Sound and rumble

`host.Audio` is a `LoopAudio`: the same spatial sound a `Game` gets, without implementing `Game`. After each tick, set the listener, play the tick's one-shots, name the loops that should be audible and end the tick:

```csharp
// Once: buses, effects, group volumes and the voice limit.
host.Audio.Mixer.AddBus("outdoor").Effects.Add(new Reverb { RoomSize = .3f, Wet = .15f });
host.Audio.Mixer.VoiceLimit = 48;

// In the loop:
for (int i = 0; i < ticks; i++)
{
    mySim.Step(command);
    var audio = host.Audio;
    if (mySim.Paused) { audio.Hold(); continue; }
    audio.Listener = new(eye, right) { Velocity = velocity };
    foreach (var shot in mySim.Shots)
        audio.Play(new(Rifle, shot.Muzzle, ReferenceDistance: 3, MaxDistance: 400) { Priority = 2, Bus = "outdoor" });
    audio.Loops.Add("wind", new(Wind, Volume: .4f, Group: AudioGroup.Ambience));
    if (mySim.Engine is { } engine) audio.Loops.Add("engine", new(Engine, engine.Position, Pitch: engine.Rpm / 3000f));
    audio.EndTick();
}
```

`Play` takes a `SpatialSound` and `Loops` is an `AudioLoops`, so everything in the [audio guide](audio.md) applies: recorded and streamed clips, pitch and start offsets, priorities and voice stealing, buses and effects, low-pass, distance filtering, occlusion and Doppler. `EndTick` runs the same `AudioPlayer` as the generated hosts, retargets playing voices to the listener, keeps exactly the loop keys it was given and starts the one-shots in order, then clears both for the next tick. The game never touches mixer slots, the device or its lock: the host opens the device at 48 kHz on the first voice, mixes on the device's thread and hands commands over under its lock.

| Call | Effect |
| --- | --- |
| `Hold()` | Fade the loops while the game holds a tick, such as when paused. The next `EndTick` starts the loops it names again. One-shots play out. |
| `Muted`, `ToggleMute()` | Silence every voice and refuse new ones. Loops return on the first tick after unmuting. |
| `Stop()` | Cut every voice and effect tail, such as on a respawn or level change |
| `Rumble(new(strong, weak, ms))` | Rumble the pad that sent the latest pad event, or the first pad. `host.Rumble` does the same. |
| `Record(path)`, `StopRecording()` | Write what the device plays to a 32-bit float stereo WAV. Headless audio mixes one tick of sound for each `EndTick`. |
| `Report()` | Driver, rate, voices started, stolen and dropped, rumbles. Part of `host.Report()`. |

Focus loss leaves sound playing, as in the generated desktop host, while `ActionInput` releases every control. Pause or mute on `FocusLost` if the game wants silence in the background. A game without a window, such as a server, a bot or a test, creates `new LoopAudio(options, headless: true)`. Offscreen hosts get headless audio too. Headless audio never opens a device and decodes clips only [for a recording](audio.md#record-the-sound): it follows each voice by its clip's header and the tick clock, so stealing and loop restarts still happen as they would on a device.

`LoopOptions.Parse` reads `--mute`, `--record-audio FILE.wav` and `--audio-trace FILE.json`. A trace writes every voice command on exit and adds a hash of them to the report. Traced audio answers from the tick clock even when a device plays, so a headless run and a windowed run of the same input issue the same commands.

## Options, captures and profiling

`LoopOptions.Parse` reads the options every game-owned host shares and returns the rest for the game:

| Option | Effect |
| --- | --- |
| `--width N`, `--height N`, `--quality NAME` | Window size and render quality, as for `mantis play` |
| `--offscreen` | Draw into offscreen targets without a window |
| `--lockstep` | One tick per frame with a blend of 1, ignoring the wall clock. The same input gives the same frames on every machine. |
| `--frames N` | Stop after N presented frames |
| `--capture FILE.png` | Write a frame to a new PNG with a JSON receipt beside it |
| `--capture-frame N` | The frame to capture, counted from 0. Defaults to the last of `--frames`. |
| `--profile` | Time every frame and add statistics to the report |
| `--trace FILE.json` | Write a [frame trace](frame-traces.md) on exit: where the time of the frames around the slowest ones went |
| `--reload SIGNAL` | Reload assets from the signal file of `mantis play --watch` |
| `--watch-assets DIR` | Reload assets whenever a file under DIR changes |
| `--reload-captures DIR` | Capture the frame after each reload outcome to `DIR/reload-NNNNNN.png`, named by the revision, and record it in the outcome |
| `--mute` | Start with sound muted |
| `--record-audio FILE.wav` | Write what the audio device plays to a new WAV file. With `--offscreen` it is mixed tick by tick, in time with the frames of a `--lockstep` run. |
| `--audio-trace FILE.json` | Write every voice command and add their hash to the report, as [above](#sound-and-rumble) |

Two choices have no option on the command line. `LoopOptions.AntialiasLitScenes` turns multisampling on or off for every lit scene; left null, the [quality preset](render-profiling.md#choose-quality) decides. A settings screen can change it between frames with `host.Renderer.AntialiasLitScenes`, and `host.Renderer.Anisotropy` from 1 to 16 sets the [texture filtering](surface-maps.md) of every material, or null for each texture's own. `host.Renderer.SmoothEdges` turns on [cheap edge smoothing](edge-smoothing.md) and `host.Renderer.HdrOutput` uses the range of an [HDR screen](hdr.md#show-highlights-on-an-hdr-screen). `host.Renderer.Prepare(scene)` builds the shaders of a scene [before it shows](pipeline-cache.md#prepare-what-a-game-will-need), so new weather does not stall play.

`host.Capture(path)` captures the next presented frame from game code, for example on a screenshot key. `host.Report()` returns frames, ticks, dropped ticks, the driver, draw calls, triangles, captures, reload outcomes and the audio report. With `--profile` it adds the mean, median, 95th percentile and maximum of the frame time, the renderer's CPU submission time and its wait for the GPU:

```json
{"frames":60,"ticks":60,"droppedTicks":0,"driver":"WebGPU wgpu-native 29.0.1.1 / vulkan / llvmpipe ...","drawCalls":2,
 "profile":{"frameMs":{"count":59,"mean":5.996,"p50":4.256,"p95":7.762,"max":89.212},"submissionMs":{...},"waitMs":{...}}}
```

For per-pass timings, set `host.Renderer.ProfileFrames` and read `host.Renderer.LastTimings` after each `Present`, as described in [render profiling](render-profiling.md).

## Crash reports

A windowed `LoopHost` writes a [crash report](crash-reports.md#games-that-own-their-loop) when the game crashes on any thread. `host.Crashes` tells the next start about it and takes the game's own facts, such as its seed and recorded commands.

## Hot reload

With `--watch-assets Assets` the host checks the directory ten times a second. After a change has held still for one check, it loads `manifest.json` and its files, installs them for the game's assembly with `Assets.Replace` and raises `AssetsReloaded`. Rebuild meshes, materials and other presentation caches in the handler. The simulation is the game's, so nothing is replayed: keep gameplay state out of assets, or reload it yourself.

```csharp
host.AssetsReloaded += assets => view.Rebuild(assets);
```

A file that fails to load leaves the running assets in place. A handler that throws restores the previous assets, runs the handler again with them and appends `reload failed, showing the last good version` to the window title. Both report the error on stderr and in `host.Reloads`. Set `LoopOptions.AssetAssembly` when the assets are not embedded in the entry assembly.

### Prepare and watch with the CLI

A game-owned host uses the same asset pipeline as a `Game` project. Point `--project` at the folder of its executable project:

```sh
mantis prepare --project samples/Picket
mantis check --project samples/Picket
mantis play --watch --project samples/Picket
```

`prepare` compiles everything `Art/prepare.json` declares, including [surface, unlit and vertex functions](surface-shaders.md), `globals`, sounds, textures and meshes, writes `Assets/Prepared/` and the generated `Assets/manifest.json`, and reuses unchanged outputs without starting a compiler. See [Prepare assets](preparation.md). The game embeds `Assets/` as before, so a build after `prepare` carries the compiled shaders.

`check` validates the assets without building or running the game: prepared outputs must be current, `manifest.json` and every file it names must load as `Assets.Load` would load them, every group in `Assets/packs.json` must load, and the packs an export writes must read back. It prints the asset list and returns 2 with the reason when something fails.

`play --watch` builds the project and runs its executable with the same arguments, `--watch` replaced by `--reload SIGNAL`: `mantis play --watch --project samples/Picket --lockstep` runs `Picket play --lockstep --reload SIGNAL`. Edits under `Art/` and `Assets/` are prepared while it runs, and the host installs each new generation through `AssetsReloaded`, so a changed surface function shows up without a restart. A compile error keeps the last good version on screen and reaches stderr naming the file and line, such as `Art/turf.glsl:8`. C# edits still need a restart. Pass `--reload-captures DIR` to keep a frame of each reload for review.

## Test it

Drive the actions headless by calling `Set` and `Add`, or `Apply` with constructed `Mantis.Platform.Event` values. On the desktop, push the same events into the real stream with `EventQueue.Push` before `BeginFrame` and run with `--lockstep` so each frame is one tick. [picket-smoke](../tests/picket-smoke.cs) runs one script of events headless and in an Xvfb window and requires the same command hash and state, then remaps a key, saves the bindings and checks that the old key no longer moves. It also traces Picket's sound in both runs: the headless run must decode nothing, the windowed run must play through the `dummy` audio driver and record a WAV, and both must issue the same voice commands, including the loop fades on pause and mute. Picket draws its ground with an unlit [turf function](../samples/Picket/Art/turf.glsl) that reads the project global `mow`. The test requires current prepared assets and a passing `mantis check`, finds the mown lanes in a window capture and in the Linux export's frame from asset packs, then runs a copy under `mantis play --watch`, repaints the function, breaks it and repairs it, and checks each reload's capture.

```sh
dotnet run tests/picket-smoke.cs
dotnet samples/Picket/bin/Release/net11.0/Picket.dll play --profile
```

## Ship it

`mantis export desktop` publishes a game-owned host the same way as a `Game` project. Point `--project` at the folder of an executable project that references `Mantis.Native` and imports `Mantis.Gpu.targets`, as [Picket.csproj](../samples/Picket/Picket.csproj) does:

```sh
mantis export desktop --project samples/Picket --out artifacts/picket --target win-x64,osx,linux-x64 --archive
```

The export builds the game's own project for each target, so the executable takes the game's own arguments, such as `Picket play --lockstep` or `Picket headless --frames 60`. It has the same layout, naming, icon, version, native libraries, universal macOS app and signing hook as any export, read from the same properties in the project file. See the [shipping guide](shipping.md#game-owned-hosts).

With `Assets/packs.json`, or `--assets packs`, the export writes `core.mpak` and one pack per group into `assets/` beside the executable, or `Contents/Resources/assets` in a macOS app. `LoopHost` mounts them when it starts, so `Assets.Load(typeof(MyGame).Assembly)` and `LoadGroup` read from the packs with no path in game code. `host.AssetPacksFolder` names the folder and `Report()` says `"assets": "packs"`. Code that runs before the host is created can call `AssetPacks.Discover()` itself. Keep the packs out of the assembly by embedding `Assets/` only when `MantisAssetPacks` is not set:

```xml
<EmbeddedResource Include="Assets/**/*" LogicalName="%(Identity)" WithCulture="false" Condition="'$(MantisAssetPacks)' != 'true'" />
```

The export publishes the project as it is. Set `<PublishTrimmed>true</PublishTrimmed>` in it to shrink the executable, as the generated host does, once the game is trim-safe. Like a `Game` project's, the export refuses stale prepared assets and bakes stale [finishes](finishes.md), so run `mantis prepare --project DIR` after editing `Art/`.

## Limits

- Desktop only, for play and for export. The browser host still runs `Game` projects. The control names already match the browser's.
- `mantis run`, `capture`, `review` and MCP don't know a game-owned simulation. Record and replay commands in the game, as Picket's command hash does.
- Reloads replace assets. C# changes need a restart.
