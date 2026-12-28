// Connects the page canvas to the shared C# renderer. gpu.js opens the WebGPU device; Mantis.Graphics draws.
import { install, openDevice, adapterName, readTexture, live, pipelineCacheStats, flushPipelineCache, compiled, compileState, pictureShown,
    deviceLost, deviceGone, deviceGeneration, restored, currentDevice } from './gpu.js';

const unavailable = 'WebGPU is unavailable. Use a browser with WebGPU enabled.';

/**
 * Open WebGPU early, with the pipelineCache and background of the createRenderer call that follows, so that it works
 * beside the download. Throws at once when the browser has no WebGPU.
 */
export async function openRenderer({ capture = false, pipelineCache = !capture, background = false } = {}) {
    if (!await openDevice({ pipelineCache, background })) throw new Error(unavailable);
}

/** Pipelines requested and compiled so far, for a loading notice. */
export { compileState };

// The value of a 16-bit float.
const half = bits => {
    const exponent = bits >> 10 & 31, fraction = bits & 1023;
    const size = exponent ? 2 ** (exponent - 15) * (1 + fraction / 1024) : fraction * 2 ** -24;
    return bits & 0x8000 ? -size : size;
};

const qualities = ['auto', 'review', 'standard', 'cinematic'];

/**
 * Open WebGPU for the canvas before .NET draws its first frame. Returns the renderer facts the page uses.
 * Films ask for the cinematic quality when the page leaves it automatic. Pages that present keep a pipeline
 * cache in IndexedDB and compile what earlier visits to this game used; capturing pages, such as tests,
 * do not unless pipelineCache is true or { keep: n }. Without background, this returns once the recorded
 * pipelines have compiled, or at once with { defer: true }, to compare startup.
 * hdr: true shows highlights brighter than white on an HDR screen, and smoothEdges: true runs FXAA over lit scenes.
 * background: true compiles new pipelines without freezing the browser. A frame that needs one is then held back:
 * draw it again through settle(), or once compiling is false.
 */
export async function createRenderer(canvas, runtime, { cinematic = false, quality = 'auto', profile = false, capture = false,
    pipelineCache = !capture, resolution = '', playback = false, background = false,
    hdr = false, smoothEdges = false, queueLimit = 2 } = {}) {
    if (queueLimit !== 1 && queueLimit !== 2) throw new RangeError('Expected queueLimit of 1 or 2.');
    if (!qualities.includes(quality))
        throw new Error('Invalid quality. Expected auto, review, standard or cinematic.');
    const device = await install(runtime, canvas, { pipelineCache, background });
    if (!device) throw new Error(unavailable);
    const adapter = adapterName();
    const software = /swiftshader|llvmpipe|lavapipe|software/i.test(adapter);
    let submitted = 0, shown = null, latest = null, tick = 0, simulationMs = 0;
    const output = typeof window === 'undefined' ? globalThis : window;
    runtime.setModuleImports('renderer', {
        canvasWidth: () => canvas.width,
        canvasHeight: () => canvas.height,
        // Automatic quality draws films with multisampling on hardware, like the desktop's auto quality.
        quality: () => quality === 'auto' && cinematic && !software ? 'cinematic' : quality,
        // Capturing pages draw offscreen and read every frame back, as headless browsers cannot read a WebGPU canvas.
        capture: () => capture,
        lost: deviceLost,
        generation: deviceGeneration,
        // Dynamic resolution as 'budget|scale', such as '16.7|0.5-1'. The page's halves apply over the film's
        // defaults, and an empty half keeps the one below, so a budget alone keeps the film's range.
        resolution: () => resolution,
        hdr: () => hdr,
        smoothEdges: () => smoothEdges,
        // Film playback at automatic quality aims for 60 fps from 0.4 scale on hardware. A software renderer
        // resizes the film's canvas instead, so its host keeps a fixed scale.
        filmResolution: () => !cinematic || !playback || quality !== 'auto' ? '' : software ? 'off|' : '16.7|0.4-1',
        // Read a frame only when the page asks for it. Reading every frame floods a slow device with copies.
        frame: (texture, width, height, hdr) => {
            shown = { texture, width, height, hdr };
            latest = null;
        },
        beginSubmission: () => {
            submitted++;
            performance.mark('mantis-submit');
        },
        // The C# host's profile of the frame just drawn, with the page's simulation time and tick added.
        profile: json => {
            const data = JSON.parse(json);
            data.tick = tick;
            data.simulationMs = simulationMs;
            simulationMs = 0;
            output.mantisProfile = data;
        },
    });
    // The output texture holds the last frame until the next one, so a later read still sees it.
    function pixels() {
        if (!shown) return null;
        const { texture, width, height, hdr } = shown;
        return latest ??= readTexture(texture, width, height, hdr ? 8 : 4).then(pixels => {
            if (!hdr) return { width, height, pixels };
            // Values above one are brighter than white. A picture for a standard screen clips them.
            const values = Float32Array.from(new Uint16Array(pixels.buffer), half);
            return { width, height, pixels: Uint8ClampedArray.from(values, v => v * 255), values };
        });
    }
    // Pages normally keep two frames in flight, so a slow device never builds a backlog. One frame is not enough:
    // Firefox notices finished work only when the next submission polls the device, or on a 100 ms timer, so a
    // page that waits for the last frame before submitting again drops to 10 frames per second.
    const inFlight = new Set();
    let frames = 0, redraw = null;
    // Each device is lost at most once, so this waits for one after the other.
    const watch = () => currentDevice().lost.then(restored).then(() => {
        const replaced = currentDevice() !== watched;
        watched = currentDevice();
        shown = latest = null;
        redraw?.();
        if (replaced) watch();
    });
    let watched = device;
    watch();
    return {
        adapter: adapter || 'WebGPU',
        /** True while the device still works on any frame passed to drawn(). */
        get busy() { return inFlight.size > 0; },
        queueLimit,
        /** True while the device holds as many frames as a page should queue. Pages skip a draw then. */
        get behind() { return inFlight.size >= queueLimit; },
        // The premiere bounds its own queue and waits for every submission at cuts and on the final hold.
        get inFlight() { return inFlight.size; },
        idle: () => Promise.all(inFlight),
        /** Mark the end of a frame's submissions. */
        drawn: () => {
            frames++;
            // Rejects when the page unloads or the device is lost; either way the frame is no longer pending.
            const done = () => inFlight.delete(work);
            const work = currentDevice().queue.onSubmittedWorkDone().then(done, done);
            inFlight.add(work);
        },
        /**
         * True after a frame was held back until the pipelines it needs have compiled, and while a lost device is
         * being replaced. Pages keep their last picture then.
         */
        get compiling() {
            if (deviceLost()) return true;
            const { started, finished, held } = compileState();
            return held && finished < started;
        },
        /** True when the last frame was not shown because it needed a pipeline that was still compiling or a new device. */
        get held() { return deviceLost() || compileState().held; },
        /** How often the page opened another device after a lost one. */
        get restores() { return deviceGeneration(); },
        /** True once a lost device was given up. */
        get gone() { return deviceGone(); },
        /** Hear about each lost device once another one is open, so a still picture can draw again. */
        restored: action => { redraw = action; },
        /** Lose the device on purpose, as a restarting graphics driver does, to test a page. */
        loseDevice: () => currentDevice().destroy(),
        /** Pipelines that compile in the background now, and a promise for when all of them have. */
        get pending() { return compileState().started - compileState().finished; },
        compiled,
        /** Call draw until it shows a complete frame. progress gets the pipelines compiled and requested so far. */
        settle: async (draw, progress) => {
            for (;;) {
                await restored();
                draw();
                if (deviceLost()) continue;
                if (!compileState().held) {
                    Promise.all(inFlight).then(pictureShown);
                    return;
                }
                let waiting = true;
                const ready = compiled().then(() => { waiting = false; });
                while (waiting) {
                    const { started, finished } = compileState();
                    progress?.(finished, started);
                    await Promise.race([ready, new Promise(resolve => setTimeout(resolve, 100))]);
                }
            }
        },
        /** Frames passed to drawn() since the page opened. */
        get frames() { return frames; },
        software,
        get submissions() { return submitted; },
        /** The last captured frame as RGBA rows, or null before the first frame. An HDR frame also has its values as floats. */
        pixels,
        /** The last captured frame as base64 PNG, like canvas.toDataURL without its prefix. */
        png: async () => {
            const { width, height, pixels: data } = await pixels();
            const surface = new OffscreenCanvas(width, height);
            surface.getContext('2d').putImageData(new ImageData(data, width, height), 0, 0);
            const blob = await surface.convertToBlob({ type: 'image/png' });
            const bytes = new Uint8Array(await blob.arrayBuffer());
            let text = '';
            for (let i = 0; i < bytes.length; i += 0x8000) text += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
            return btoa(text);
        },
        /** Call draw for each item in turn, waiting for what it returns, such as png(), before the next. */
        each: async (items, draw) => {
            const results = [];
            for (let index = 0; index < items.length; index++) results.push(await draw(items[index], index));
            return results;
        },
        /** Textures and buffers the renderer still holds. */
        live,
        /** Pipelines compiled ahead of use, served from the cache and compiled on first use. See gpu.js. */
        pipelines: pipelineCacheStats,
        /** Wait until the pipeline cache has stored what this page recorded. */
        flushPipelines: flushPipelineCache,
        /**
         * Time the simulation entry points of a .NET game export so the profile
         * of each frame carries its simulation time and tick. GPU time is measured by the desktop profiler.
         */
        instrument: host => {
            if (!profile) return host;
            const game = Object.create(host);
            for (const name of ['Seek', 'Advance', 'AdvanceCommands', 'AdvanceParty', 'Animate']) {
                if (!host[name]) continue;
                Object.defineProperty(game, name, { value(...args) {
                    const start = performance.now();
                    tick = host[name](...args);
                    simulationMs += performance.now() - start;
                    return tick;
                } });
            }
            return game;
        },
    };
}
