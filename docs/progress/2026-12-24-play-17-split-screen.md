**PLAY-17: two to four players share a screen**

[Issue 555](https://github.com/TorstenDittmann/mantis/issues/555) · [Guide](../split-screen.md)

A command game took input from one player, and extra cameras left out the interface, sky haze, ambient occlusion and reflections. Now a `PartyGame` seats up to four people at one computer. Each has their own commands, controller, bindings and rumble. They join and leave during play, and one `mantis.game/3` recording holds everyone's commands and seats. `Scene.Panes` draws a complete scene for each of them, with every effect and an interface of its own.

- **Shared rules.** `OnCommands` receives the same span of commands as an online rule. The desktop and browser hosts seat devices with the same `PartyControls`, so both follow the same rules.
- **An unplugged controller** makes only its player `Away`. The others keep their devices and held buttons. The game decides what waits.
- **A pane is a renderer of its own** inside the window's renderer. It has its own targets, histories and shadow maps. Devices, compiled programs, meshes, instances and textures are shared, and all panes go into one command buffer.
- **Rewinds** turn time for everyone. Nobody loses their seat when play goes back to before they joined.

Verification on Linux with Lavapipe and headless Chromium:

- `dotnet test tests/Mantis.Tests -c Release` passes. [PartyTests](../../tests/Mantis.Tests/PartyTests.cs) records 400 ticks of four players who join, leave and lose controllers, and replays them to the same state, also from checkpoints, after a reload and after a rewind.
- `dotnet run tests/panes-smoke.cs` compares every pane with the same view drawn alone. All 40 panes in 15 frames have no different pixel at review and at cinematic quality on Vulkan, and 8 in 5 frames on WebGPU.
- `dotnet run tests/party-smoke.cs` joins with a keyboard and virtual controllers in a real window and in a browser export, unplugs one, and replays the live run to the same state.

Not measured: frame times of four views on a real graphics card. Four panes draw four sets of shadow maps, and a shared set for the same sun is the first thing to try if that is too slow. Motion vector captures reject panes.

**Next:** a four-player kart race on the existing vehicles, in its own pull request.
