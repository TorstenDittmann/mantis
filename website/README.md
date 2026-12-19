# Mantis landing page

SvelteKit, Svelte 5 and strict TypeScript. The static adapter prerenders the homepage, showcase and four scene pages into `build/`. Existing `.html` links work on a plain file server.

## Develop

Run these commands in `website/` with Bun (`mise install` at the repository root provides the pinned version).

```sh
bun install --frozen-lockfile
bun run check
bun run dev
```

A clean checkout has all nine feature clips. The hero and scene pages show posters when the local captures or players are absent. The Bun scripts run `prepare.mjs` to copy the license, credits and fallback poster and detect available media. Restart the dev server after generating media.

## Generate the full site

Use .NET 11, Python 3 and Bash. The native capture also requires FFmpeg with libx264 and a Vulkan or Metal GPU. Reuse existing captures by skipping the first command.

```sh
bash capture.sh
python3 export.py
bun run build
python3 -m http.server 4173 --directory build --bind 127.0.0.1
```

Publish the contents of `build/` at the site root over HTTPS. Serve `.wasm` as `application/wasm` and enable compression for the framework files. No Node server or SPA fallback is needed. The extracted build archive can be served directly with `python3 -m http.server 4173 --bind 127.0.0.1`.

The [First Light](../samples/FirstLight) capture produces a 3200 × 1612 landscape montage and a 1440 × 1612 portrait crop. The export script builds all four WebGPU players, including the manually launched knight scene, and adds pause and readiness hooks to their generated copies. Keep `static/public/` and `build/` out of Git. The gallery uses the definitions in [scenes.ts](src/lib/scenes.ts) to link to the prerendered scene pages. Each scene opens a single same-origin player.

## Verification

With the full build served at [localhost](http://127.0.0.1:4173/), run `bun run test` in a second terminal. Install Chromium with `bunx playwright-core install chromium` or point `CHROMIUM_PATH` at a local WebGPU-capable Chromium executable. Use `MANTIS_SITE` to test another URL.

The browser tests cover hover playback, reduced motion, scene navigation, pause and resume, mobile navigation, failed downloads and missing WebGPU. Verify performance separately on target devices.

DM Sans sets the interface text and Space Grotesk sets the hero heading. Font licenses are in `static/fonts/`. The Apple and Linux marks come from Simple Icons 16.32.0 (CC0).

## Bento previews

Six WebGL scenes use 960 × 630 review captures from c36cf51. Tide switches cameras in the starter game, and Cloth uses a native knight sequence. The 1200 × 960 clip for Reload calls GameSession.Reload at ticks 60 and 155 with different patina settings on a single Verdigris vessel. The two poster halves show its polished and weathered finishes. The page requests a single clip on hover or keyboard focus, suspends the hero, and restores the still on exit. Reduced motion keeps stills in place.
