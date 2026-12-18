# Mantis landing page

The static site consists of the HTML pages, images/, previews/, fonts/, mantis-landing-51.css, site.js, mark.svg and the generated public directory. The preview archive includes the generated files. From the extracted directory, run `python3 -m http.server 4173 --bind 127.0.0.1` and open [the local site](http://127.0.0.1:4173/). WebAssembly requires HTTP. Serve .wasm as application/wasm and enable compression for the framework files.

## Rebuild from the Mantis repository

Run these commands from website/ on Apple Silicon with .NET 10, the wasm-tools workload, Xcode command line tools, Python 3, curl and FFmpeg with libx264. First Light fetches hash-checked Poly Haven textures on first use.

```sh
bash capture.sh
python3 export.py
bash ../samples/FirstLight/Web/build.sh
python3 armor.py
python3 -m http.server 4173 --bind 127.0.0.1
```

The homepage selects a 3200 × 1612 landscape video or a 1440 × 1612 portrait crop. The capture uses the [First Light](../samples/FirstLight) Metal sample at 30 fps. Its credits and the Mantis MIT license ship with the site. The six WebP stills in images/ come from local WebGL review captures of Mantis revision c36cf51 at 2560 × 1680. The player builds use the worktree revision. The Tidepool pair shows tick 30 from the same starter game in both views. The cape is a frame of the hero capture. Each export retains its own license files. The website adds a pause hook to the exported cinema loop, leaving the shared Mantis player unchanged. Serve frame documents from the same origin as the page. Keep public/ out of Git.

## Verification

With playwright-core and its matching Chromium installed, run `node smoke.cjs` while the server runs. CHROMIUM_PATH can point to an installed Chromium executable. MANTIS_SITE overrides the preview URL. The test checks the hero and guide link, one player per scene page, pause and resume, mobile navigation, reduced motion, failed downloads and missing WebGL 2.

For a visual check, watch the montage through the sunrise and loop point. Open Showcase and visit Pelagic, Ornithopter and Clerestory in turn. Check pause controls, contrast and narrow layouts. Verify performance separately on target phones and GPUs before publication.

DM Sans is the default interface font. Space Grotesk sets the hero heading. Font licenses are in fonts/. The Apple and Linux marks come from Simple Icons 16.32.0 (CC0).

## Armor viewer

Run `bash ../samples/FirstLight/Web/build.sh` with the browser sample prerequisites, then `python3 armor.py`. The resulting public/armor/ directory starts on the knight chapter. The downloadable site includes this directory. For Yeet, publish the viewer separately and point the staged copy of site.js at its public URL. The viewer starts on explicit launch only. Desktop card hovers play recorded clips without starting extra WebGL instances.

Keep the site stylesheet filename distinct from the exported players' style.css files. When staging for Yeet, give changed JavaScript and CSS files fresh versioned filenames and update their references in every top-level HTML file. Yeet served a previous site.js on a new deployment. Verify the computed header layout and DM Sans font on the public deployment.

## Bento previews

Keep previews/ alongside images/. Six WebGL scenes use 960 × 630 review captures from c36cf51. Tide switches cameras in the starter game, and Cloth uses the native Metal knight sequence. The 1200 × 960 clip for Reload calls GameSession.Reload at ticks 60 and 155 with different patina settings on a single Verdigris vessel. The two poster halves show its polished and weathered finishes. The page requests a single clip on hover or keyboard focus, suspends the hero, and restores the still on exit. Reduced motion keeps stills in place.

Run `node hover.cjs` alongside the smoke test. It checks all nine clips, playback exclusivity, exit behavior and reduced motion. Set CHROMIUM_PATH for a local Chromium executable.
