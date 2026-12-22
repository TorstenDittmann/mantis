**Website redesign**

No roadmap ID. The home page, showcase and scene pages in [website](../../website/README.md) have a new design, structure and copy. The Bridge Wakes page keeps its own look.

The home page now covers the engine: one square lit three ways, twelve features with a picture or clip each, the passes of one frame, an agent changing the starter game, and the starter game itself, playable in the page. `website/export.cs` builds that game with `mantis new` and `mantis export web`. `--starter` builds only the game.

`capture.sh` and the pictures and clips of the old home page are gone. The website README lists the sample, seed and ticks behind each new picture.

Verification, from `website/`:

```sh
bun install --frozen-lockfile
dotnet run export.cs -- --starter
bun run check
bun run build
```

`check` reports no errors or warnings and the build passes. The pages were checked in Chromium at 1440, 768 and 390 pixels wide. The starter game was checked with a software WebGPU adapter by reading back its frames.

Not checked: the site on a hardware GPU, Safari or Firefox, and the five scene players, which were not exported for this change. Next, export every player and publish the build.
