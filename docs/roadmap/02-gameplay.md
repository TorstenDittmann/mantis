# Playable games and input

[Roadmap](../roadmap.md) · [HUDs](../ui.md) · [Fonts](../fonts.md) · [Sound](../audio.md) · [Profiles](../saves.md)

**Goal.** The same game supports a complete session through native and browser hosts, with accessible controls and recoverable local progress.

## Checklist

- [x] `PLAY-01` Complete a 2D shooter and a 3D objective route deterministically. [Starfall and Breakwater replays](../../tests/examples-smoke.cs)
- [x] `PLAY-02` Recover supplies, jump and extract at tick 270. Inspect a rejected interaction and cut ice through recorded commands. [Outpost regression](../../tests/commands-smoke.cs)
- [x] `PLAY-03` Exercise simultaneous key presses, mouse input, simulated controller input, focus loss and takeover. [desktop test](../../tests/command-native-smoke.cs) and [browser test](../../tests/command-web-smoke.cs)
- [x] `PLAY-04` Draw a camera-independent HUD and navigate a menu with disabled items and pointer hit testing. [HUD tests](../../tests/Mantis.Tests/HudTests.cs)
- [x] `PLAY-05` Verify stereo positioning, distance attenuation, bounded voices and mixer controls. [Audio tests](../../tests/Mantis.Tests/SpatialAudioTests.cs)
- [x] `PLAY-06` Migrate saves, recover a corrupt primary copy and isolate live data from replay. [Save tests](../../tests/Mantis.Tests/SaveTests.cs) and [host restarts](../../tests/profile-smoke.cs)
- [x] `PLAY-07` Remap keys and controller actions in a project, persist the bindings and handle conflicts. Prove old command recordings still produce the same outcomes. [Binding rules](../bindings.md), [unit tests](../../tests/Mantis.Tests/BindingTests.cs), [native](../../tests/command-native-smoke.cs) and [browser](../../tests/command-web-smoke.cs) regressions.
- [x] `PLAY-08` Exercise pause, restart, text entry, resizing, display scaling and keyboard-only and controller-only menus through both hosts. Test device loss during a held action. [Host checks](../../tests/playability-smoke.cs), [input tests](../../tests/Mantis.Tests/TextInputQueueTests.cs) and [guide](../playability.md)
- [x] `PLAY-09` Ship an original sample with win, defeat, interruption, resume and a profile upgrade. Verify an agent can replay every outcome without writing a live save. [Starfall](../../samples/Starfall) and [game loop regression](../../tests/game-loop-smoke.cs)
- [ ] `PLAY-10` Record results on physical controllers, sound devices and supported screen sizes and browsers, including blocked pointer capture and audio activation. [Device procedure](../playability.md#check-a-physical-device), [restricted iframe test](../../tests/command-web-smoke.cs) and [audio activation test](../../tests/project-web-smoke.cs). Physical results are outstanding.
- [x] `PLAY-11` Loop ambient beds and machine sounds, cross-fade them, bend their pitch and stop them through both hosts. The same replay must send the same audio commands. [Loop tests](../../tests/Mantis.Tests/LoopingAudioTests.cs) and [browser regression](../../tests/loops-web-smoke.cs)
- [x] `PLAY-12` Let a game own its main loop, input model and commands. Poll raw events, step a fixed tick, draw with interpolation and remap 30 or more actions with payloads, with captures, profiling and asset reloads on request. [Guide](../game-loop.md), [action tests](../../tests/Mantis.Tests/ActionMapTests.cs) and [Picket regression](../../tests/picket-smoke.cs)
- [x] `PLAY-13` Load TTF, OTF, WOFF and WOFF2 fonts and draw German, Russian and Chinese text with fallback faces, wrapping, CJK line breaking, alignment, clipping and colored runs. Keep a glyph atlas within its memory budget and match Vulkan and WebGPU captures. [Font guide](../fonts.md), [font and Brotli tests](../../tests/Mantis.Tests/FontTests.cs) and [desktop and browser capture](../../tests/fonts-smoke.cs)
- [x] `PLAY-14` Build menus from labels, buttons, toggles, sliders, dropdowns, text fields, images, scroll areas, tooltips and modal dialogs in rows, columns, flows, grids and anchored boxes with shared themes. Navigate them by pointer, wheel, keys and controller, run fades and slides, and test them headlessly. [Interface guide](../ui.md#build-an-interface-screen), [widget tests](../../tests/Mantis.Tests/UiTests.cs) and [desktop and browser capture](../../tests/fonts-smoke.cs)

## What to preserve

Map devices to logical commands at the host boundary. The simulation consumes recorded commands. Keep edge events single-use across catch-up ticks. Use [the desktop input adapter](../../src/Mantis.Native/Inputs.cs) and [browser input adapter](../../src/Mantis.Web/wwwroot/commands.js) to reproduce a binding conflict.
