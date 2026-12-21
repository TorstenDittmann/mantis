# Mantis landing page

SvelteKit, Svelte 5 and strict TypeScript. The static adapter prerenders the homepage, showcase and five scene pages into `build/`. Existing `.html` links work on a plain file server.

## Develop

Run these commands in `website/` with Bun (`mise install` at the repository root provides the pinned version).

```sh
bun install --frozen-lockfile
bun run check
bun run dev
```

## Build the site

The site builds from `website/` alone. The license, both credits files, the First Light poster, fonts, images and the nine feature clips are committed here. `bun run build` downloads the five prebuilt WebGPU players from the [website-players release](https://github.com/TorstenDittmann/mantis/releases/tag/website-players) into `static/public/` when that folder has none, and checks the archive against its `.sha256` file. A local export from `export.cs` takes precedence. Set `MANTIS_PLAYERS=skip` to build with posters only, or `MANTIS_PLAYERS_URL` to use another archive with a `.sha256` file beside it. `bun run dev` and `bun run check` never download. The scene pages show posters while the players are absent. `static/public/players.json` records the commit the downloaded players were exported from. Restart the dev server after adding media.

```sh
bun install --frozen-lockfile
bun run build
python3 -m http.server 4173 --directory build --bind 127.0.0.1
```

Publish the contents of `build/` at the site root over HTTPS. Serve `.wasm` as `application/wasm` and enable compression for the framework files. No Node server or SPA fallback is needed.

## Regenerate the players and media

The [Website players workflow](../.github/workflows/website-players.yml) exports the four scene players and the streaming premiere and replaces the release archive. It runs on pushes to `main` that touch the engine, these samples or the export scripts, and from the Actions tab. To export locally instead, use .NET 11 with the wasm-tools workload from the repository root. The native hero capture also requires Bash, FFmpeg with libx264 and a Vulkan or Metal GPU, and is optional.

```sh
dotnet run website/export.cs -- --no-bridge
dotnet run website/export.cs -- --bridge --stream
bash website/capture.sh
```

`export.cs` also refreshes `static/LICENSE.txt` and the files in `static/credits/` from the repository. `capture.sh` writes the hero clips to `static/public/` and replaces the committed poster `static/images/first-light.jpg`. The [First Light](../samples/FirstLight) capture produces a 3200 × 1612 landscape montage and a 1440 × 1612 portrait crop. The export script adds pause and readiness hooks to the generated players, including the manually launched knight scene. Keep `static/public/` and `build/` out of Git. The gallery uses the definitions in [scenes.ts](src/lib/scenes.ts) to link to the prerendered scene pages. Each scene opens a single same-origin player.

## The Bridge Wakes

Run these commands from the repository root with the wasm-tools workload, Bun and .NET 11 installed. The streaming export stages a new player in `artifacts` and keeps the previous site player there when replacing it.

```sh
dotnet run website/export.cs -- --bridge --stream
cd website
bun install --frozen-lockfile
bun run check
bun run build
dotnet run preview.cs -- 4173
```

Open [the premiere](http://127.0.0.1:4173/bridge-wakes.html) or select the first film on [the showcase](http://127.0.0.1:4173/showcase.html). The dedicated page waits for a play gesture. The same-origin player advances to the last tick once and holds it. The standalone export retains normal looping behavior. The poster and the six shot studies are included with the site. A clean build without the optional export shows the poster with an availability message.

Start at [the rocket volley](http://127.0.0.1:4173/bridge-wakes.html?salvo=1) at 29.5 seconds or [the final jump](http://127.0.0.1:4173/bridge-wakes.html?jump=1) at 54.9 seconds. Replay returns to the selected starting point.

Open [How we made it](http://127.0.0.1:4173/bridge-wakes.html?making=1) from the poster or use `?making=1` directly. The story needs no WebGPU adapter. It loads the images as you scroll, and each comparison supports dragging and the arrow keys. Opening it from the final frame adds a graph of this device’s frame intervals and render scale. Replay reuses the running player.

While the poster is visible, the player draws tick 3768 to prepare the sparks, concrete fragments and lens effects for the last jump. The streaming premiere targets 16.67 ms per frame at an internal scale of 0.75 to 1, with temporal AA disabled and a lighter post-processing pass. Append `?quality=full` to use the standard effects.

[bridge-textures.cs](bridge-textures.cs) embeds the coarser mip levels, keeping up to 512 pixels on the bike and rider and 256 elsewhere. It checks reconstruction against every supplied chain before export. [bridge-package.cs](bridge-package.cs) groups the mandatory WebAssembly modules into three compressed files. After the first frame, [bridge-stream.js](bridge-stream.js) fetches only the higher levels needed by this device, starting with the bike. A missing or corrupt detail file leaves the starter texture intact. Native builds keep all levels. Use `--stage artifacts/review/public` for a separate player directory. Omit `--stream` for a regular embedded WebAssembly player in an empty destination.

The same 27 WebP images provide the poster, chapter frames, five paired rendering passes and the final before-and-after comparison in both builds. The live deployment includes no video files.

During iteration, use [preview.cs](preview.cs). It serves files from the current build on loopback, supports video range requests and looks up newly fingerprinted modules after a rebuild. Reload the page once the build finishes. A running Vite preview can retain the previous module list and return 404s for the current page. Restart Vite after each build if using that server.

For the regular embedded build only, to offer an optional recording, copy a 75-second 1080p60 MP4 of this cut to `website/static/public/bridge-wakes.mp4` before building. The poster, loading screen and error page then offer **Watch recording**. The recording only loads when requested. Without the page bundle, the static poster links directly to the standalone player. The normal sound and mute buttons always start WebGPU.

After editing [the sample](../samples/BridgeWakes), regenerate the stills and paired diagnostic passes with `dotnet run website/bridge-media.cs -c Release` from the repository root. This captures the frames in a single replay and requires FFmpeg with libwebp and a Metal or Vulkan device. Prepare and check the assets first. Run `bun run build` after the media and game export are ready. The breakdown identifies the game by its exported WebAssembly filename fingerprint.

With the build in place, set `CHROMIUM_PATH` to a Chrome executable and run the following at the repository root. Results go to `artifacts/bridge-results/`. Keep the GPU free of other rendering work during timing runs.

```sh
dotnet run tests/bridge-browser.cs -- website/build
dotnet run tests/bridge-browser.cs -- website/build --qualify
dotnet run tests/bridge-browser.cs -- website/build --profile
```

For a single timing run without per-frame profiling, use `--measure`. Timing modes accept `--fixed` to lock the internal size to the canvas, `--no-taa` to disable temporal AA and `--fast` for reduced post-processing. Each combination writes separate JSON files. Corresponding premiere parameters are `scale=1`, `taa=off` and `fx=fast`. For example, open `bridge-wakes.html?taa=off&fx=fast` to leave adaptive resolution active with both visual overrides. Only `--qualify` checks the timing limits over three passes and fails the command on a timing miss.

Pass `--port 4173` to the first command to check an already running preview on loopback. With no port, the test starts a temporary static server. If the optional recording is installed, the test also checks playback and seeking with WebGPU unavailable.

The first command tests the actual controls, clock, audio, replay, shot studies and fallback states. It also checks the existing Pelagic controls when installed. The second runs one new Chrome session with three uninterrupted playbacks at 1920 × 1080. It returns a failing exit code if any beat misses the [frame pacing target](../samples/BridgeWakes#measuring-playback). The third records the renderer’s internal dimensions on a separate run.

## Credits

DM Sans sets the interface text and Space Grotesk sets the hero heading. Font licenses are in `static/fonts/`. The Apple and Linux marks come from Simple Icons 16.32.0 (CC0).

## Bento previews

Six WebGL scenes use 960 × 630 review captures from c36cf51. Tide switches cameras in the starter game, and Cloth uses a native knight sequence. The 1200 × 960 clip for Reload calls GameSession.Reload at ticks 60 and 155 with different patina settings on a single Verdigris vessel. The two poster halves show its polished and weathered finishes. The page requests a single clip on hover or keyboard focus, suspends the hero, and restores the still on exit. Reduced motion keeps stills in place.
