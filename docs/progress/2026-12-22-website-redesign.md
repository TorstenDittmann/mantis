**Website redesign**

No roadmap ID. The home page, showcase and scene pages in [website](../../website/README.md) have a new design, structure and copy. The Bridge Wakes page keeps its own look.

The home page opens on the First Light knight. Below it are one square in three kinds of light, nine features with a picture or clip each, a clip of the automated run through Tumbledown, which a coding agent wrote, Tumbledown playable in the page, The Bridge Wakes and the install steps. `website/export.cs` exports Tumbledown with `--aot`, about 11 MB compressed, and `--game` builds only that. `website/game.css` hides the player's debugging controls and keeps the touch buttons the game uses.

`capture.sh` and the pictures and clips of the old home page are gone. The website README lists the sample, seed and ticks behind each new picture.

Verification, from `website/`:

```sh
bun install --frozen-lockfile
dotnet run export.cs -- --game
bun run check
bun run build
```

`check` reports no errors or warnings and the build passes. The pages were checked in Chromium from 390 to 2560 pixels wide. Tumbledown ran in the page in real time on a software WebGPU adapter, and a shot was fired with the mouse and by touch. Its frames were read back, because Chromium in that container cannot show a WebGPU canvas.

Not checked: the site on a hardware GPU, Safari or Firefox, and the five scene players, which were not exported for this change. Next, export every player and publish the build.
