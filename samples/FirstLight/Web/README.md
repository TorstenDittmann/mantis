# First Light in the browser

The viewer shares the camera, walking, cape collisions and hair simulation with the [Metal sample](..). It runs them in .NET 10 WebAssembly AOT. WebGL 2 renders the scene at the browser's animation frame cadence. The simulation interpolates between fixed 60 Hz ticks. The final shot stays live until you replay.

## Build on macOS

Use .NET 10 with the matching wasm-tools workload, Xcode command line tools, Python 3, curl and cwebp from libwebp. From this directory run

```sh
./build.sh
python3 -m http.server 8080 -b 127.0.0.1 -d bin/site
```

Open [the viewer](http://127.0.0.1:8080/) in a browser with hardware acceleration and floating-point render targets. The script verifies the [source maps](../maps.json), prepares the Sculta meshes and rig, publishes the AOT runtime and bundles GLSL programs. It produces a static site in `bin/site` with [credits](../CREDITS.md) and runtime notices. Keep the files together when hosting it. The loading image is a frame from First Light.

## Controls

Press P for FPS and resolution. Native follows the canvas width in device pixels, rounded to a multiple of four, with a minimum of 1,280 pixels on small screens or 1,920 on desktop and a maximum of 4,096 subject to GPU limits. The menu also offers fixed widths. The renderer keeps the selected resolution throughout playback.

Press 1–4 to jump between chapters, 5 to see the boots, 6 to follow the waterfall, Space to pause and R to restart. Drag to orbit, scroll to zoom, press C to reset the camera and F to toggle fullscreen.

## Verify rendering

With the local server running, Node.js and Chrome installed, run

```sh
npm install --prefix obj --no-save playwright-core
NODE_PATH="$PWD/obj/node_modules" node benchmark.cjs http://127.0.0.1:8080/ 2560
```

The last argument is the requested physical width. The benchmark warms nine shots, advances the simulation by 1/60 second per frame and waits for GPU completion every twelve frames. Use P for playback FPS, which also depends on the browser and display refresh rate.

Camera and shadow passes retain separate visible instance buffers. During stationary lighting the renderer copies rigid shadow depths and redraws animated casters. The opening skips the waterfall pass while its particles are inactive. On GPUs that support full-float render targets, a lookup table caches the noise values used to integrate atmospheric lighting.
