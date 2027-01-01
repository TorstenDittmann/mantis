# Mantis website

SvelteKit 3, Svelte 5 and strict TypeScript. The static adapter prerenders every page into `build/`: the home page, features, the showcase, get started, open source, one page for each guide in `docs/`, eleven game pages and five scene pages. Existing `.html` links work on a plain file server.

## Develop

Run these commands in `website/` with Bun (`mise install` at the repository root provides the pinned version).

```sh
bun install --frozen-lockfile
bun run check
bun run dev
```

A clean checkout has every still and clip on the home page. When a live player is missing or WebGPU is unavailable, a visitor can watch a recorded preview if the scene has one. The Bun scripts run `prepare.mjs` to copy the license, credits and fallback pictures and detect the exported players. Restart the dev server after exporting one.

## Preview playback

Select a picture in the showcase to see the recording or larger still. Switch views with the thumbnails or arrow keys and press Escape to close. The play and source links below each picture still open their destinations directly.

Oathbreaker, Spanbreaker and Slipface offer **Watch preview** before the game downloads. The other games have no recording, so a phone or a browser without WebGPU shows their picture and the reason. **Close game** unloads the player, including during startup, and returns to the choice of game or recording.

The home reel counts playback time only while visible. The showcase and feature cards play one clip at a time, giving priority to the card under the pointer or keyboard focus. Reduced motion and the browser's data saver turn off automatic previews. First Light starts on request and its **Orbit camera** button enables dragging and zooming inside the player.

Run `dotnet run website/clips.cs -- --compact` at the repository root with FFmpeg before starting Vite or building the site. This optional step encodes the existing clips at 768 × 432 and 30 fps for smaller players, including phones. Larger players use the originals. The deploy workflow caches the small files in `static/public/previews/`. If a source recording changes, the site uses the original until a matching small file is available.

Run `dotnet run tests/website-previews.cs -- website/build` at the repository root to check the built pages with Chromium, including the gallery, motion preferences and WebGPU fallbacks. Add `--live` to launch, pause and resume each exported gallery scene as well. Set `CHROMIUM_PATH` to use an installed browser.

## Pages

The pages under `src/routes/(site)` share the dark design in [site.css](src/site.css), where every rule sits inside `.mk`. Their features, samples, releases and install steps come from [site.ts](src/lib/site.ts). Pictures are in `static/images/site/` as `NAME.webp` and `NAME-small.webp`, and clips are in `static/previews/`. The guide pages are rendered from the Markdown files in `../docs/` by [guides.ts](src/lib/server/guides.ts) when the site is built, in the order of `docs/README.md`. The player pages under `src/routes/(play)` keep the dark design in [app.css](src/app.css).

## Search and link previews

[pages.ts](src/lib/pages.ts) holds the title, description and structured data of each page, and the preferred address of the site. [Meta.svelte](src/lib/Meta.svelte) writes them into the page. A guide takes its description from its opening sentences, or from the `summaries` in [guides.ts](src/lib/server/guides.ts) when those do not say what the guide is about.

The build draws a 1200 × 630 picture for every page into `build/og/`, which shows when someone shares a link. [cards.ts](src/lib/server/cards.ts) names the picture behind each one. A new guide gets its own from the picture of its section. A new page under `src/routes/(site)` or a new scene needs an entry in `pages.ts` and in `cards.ts`, and the type check fails without them.

## Generate the full site

Use .NET 11.

```sh
dotnet run export.cs
bun run build
python3 -m http.server 4173 --directory build --bind 127.0.0.1
```

Publish the contents of `build/` at the site root over HTTPS. Serve `.wasm` as `application/wasm` and enable compression for the framework files. No Node server or SPA fallback is needed. The extracted build archive can be served directly with `python3 -m http.server 4173 --bind 127.0.0.1`.

The export script builds eleven games and all five WebGPU scenes, and adds pause and readiness hooks to the generated scene players. `--games` builds only the games, `--game Gloop` one of them and `--films` only the scenes. One game takes three to five minutes. Oathbreaker and Spanbreaker use their own release scripts, and the others are plain [player pages](../docs/player-page.md). Oathbreaker and Hush prepare their assets first, which needs glslangValidator, naga and, for Hush, a download of its scans from Poly Haven. The games are compiled ahead of time, which needs the .NET `wasm-tools` workload. Keep `static/public/` and `build/` out of Git. The gallery uses the definitions in [scenes.ts](src/lib/scenes.ts) to link to the prerendered scene pages. Each scene opens a single same-origin player.

## Deploy with orch

[orch.pkl](orch.pkl) describes the site for [orch](https://orch.torsten.work) as a static service, so it needs no Dockerfile or image registry. The [deploy workflow](../.github/workflows/deploy.yml) builds the full site and deploys it when a push to main changes files in `website/`. Changes to the guides in `docs/`, the samples or the engine go out with the next deploy. Run the workflow by hand to publish them sooner. Every game has a job of its own beside one for the scenes, and each reuses its export until the engine, its samples or the export script change. A new game goes into the lists in [export.cs](export.cs) and the workflow, and into [scenes.ts](src/lib/scenes.ts). The cluster address is in the Actions variable `ORCH_CLUSTER`, and the cluster trusts this repository's main branch, so no secrets are stored.

To deploy from your own computer, generate the full site first. Then run these commands in `website/`. `orch deploy` uploads whatever is in `build/` to your current orch target.

```sh
orch validate
orch deploy --wait
```

`orch app history mantis-site` lists the deployed revisions and `orch rollback mantis-site REVISION` returns to one.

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

## Home page pictures

The home page uses stills and short clips of the samples, drawn by the native renderer. Scale them down and save them as WebP in `static/images/` or as MP4 in `static/previews/`.

[clips.cs](clips.cs) records every clip except `tornado.mp4` at 1080p and encodes it. It holds the sample, seed, ticks and camera of each one. On a computer with a graphics card, build the CLI and name the clips to record, for example `dotnet run website/clips.cs -- castle race`.

| Files | Sample | Seed and ticks | Preset and size |
| --- | --- | --- | --- |
| `knight`, `knight-small` | [Oathbreaker](../samples/Oathbreaker) | `OATH_STAGE=pass`, `OATH_EYE=0.14,-14.55,167.6:-1.51,-13.15,157.9:42`, tick 60 | cinematic, 3360 × 1440 |
| `knight-tall` | [Oathbreaker](../samples/Oathbreaker) | `OATH_STAGE=pass`, `OATH_EYE=0,-14.5,168.2:1.04,-15.2,158.3:62`, tick 60 | cinematic, 1080 × 1620 |
| `square-daylight`, `square-sunset`, `square-rain` | [Courtyard](../samples/Courtyard) | Seeds 0, 1 and 2, tick 1700 | standard, 2560 × 1440 |
| `fire` | [Tinderbox](../samples/Tinderbox) | Seed 0, tick 344 | cinematic, 960 × 600 |
| `water` | [Tidewater](../samples/Tidewater) | Seed 0, tick 2260 | standard, 960 × 600 |
| `physics` | [Overland](../samples/Overland) | Seed 0, tick 1010 | standard, 960 × 600 |
| `tornado.mp4` | [Touchdown](../samples/Touchdown) | The 1080p film from 0.7 to 29 seconds, without its fades, encoded from the original file at up to 14 Mbit/s | 1920 × 1080 at 60 frames |
| `destruction` | [Oathbreaker](../samples/Oathbreaker) | `OATH_STAGE=hall`, `OATH_BREAK=2,4`, `OATH_EYE=3,3.4,-52:-5,7,-70:54`, tick 210 | cinematic, 1280 × 800 |
| `oathbreaker`, `oathbreaker-side` | [Oathbreaker](../samples/Oathbreaker) | `OATH_STAGE=throne`, tick 1310, without the black bars and the subtitle | cinematic, 2560 × 1440 |
| `spanbreaker` | [Spanbreaker](../samples/Spanbreaker) | Seed 0, tick 9160 | cinematic, 1920 × 1080 |
| `views`, `views-small` | [Courtyard](../samples/Courtyard) | Seed 0, tick 1700. From left to right `square-daylight`, then captures with `--pass depth`, `albedo` and `normals` | standard, 2560 × 1440 |

`voxels` and `sprites` are crops of `outpost.jpg` and `starfall.png` in [docs](../docs). `animation`, `cloth` and `materials` are the first frames of their clips. `ob-castle` is a frame of `castle.mp4`, `climb` one of `climb.mp4` and `truck` one of `truck.mp4`. `gloop` is tick 1000 of [Gloop](../samples/Gloop) at the cinematic preset. `review` shows shot 4 of [Touchdown](../samples/Touchdown) at tick 326, from `TOUCHDOWN_EYE=38,5,9,25,18.5,-40,65`. On the right, both `Works.Topple` strengths of the grain elevator in `Crossing.cs` are 60000.

The cards for the samples without captures of their own are scaled from the pictures in [docs](../docs). `prepare.mjs` copies those pictures for the expanded view. The `clouds`, `expedition`, `gauntlet`, `nightcap` and `slipface` stills are single panels of their pictures. The `night-parade` stills are captures from its development, most of them panels of larger sheets. `playtest-small` is part of a playtest report of The Storm, and `phone-small` shows the first-person template in an iPhone simulator.

## Credits

Hanken Grotesk sets the site. The Bridge Wakes page uses DM Sans and Space Grotesk. All are under the SIL Open Font License, with the license files in `static/fonts/`. The files in `src/lib/server/fonts/` are the medium and semibold weights of Onest for the link previews.
