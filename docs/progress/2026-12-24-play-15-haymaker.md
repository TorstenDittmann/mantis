**PLAY-15 · Haymaker, and samples on the shared shake and noise**

Issue: [#551](https://github.com/TorstenDittmann/mantis/issues/551). Guide: [Game feel](../game-feel.md). The engine half is in the [first handoff](2026-12-24-play-15-game-feel.md).

- [Haymaker](../../samples/Haymaker) shows one sword cut plain and then with easing, hit stop, slow motion, shake, a spring and scattered straw. It borrows Drillyard's mannequin, which can now be built without its rifle.
- Overland, Tidewater and Undercroft make their textures with `SeededNoise`. The patterns moved, the look stayed.
- Tumbledown's powder shakes the camera with `Shake.Blast`, weaker from far away.

The recordings of these four samples are identical before and after, frame by frame.

Left alone: Tumbledown's landscape and Storm's sound noise, because other numbers would move rocks and trees or change the sound. Spanbreaker's and Bridge Wakes' shake is part of how their films are timed. Oathbreaker's shake is only controller rumble, and its Camera shake setting has nothing to turn down yet.

```sh
dotnet run tests/examples-smoke.cs
```
