import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

const wait = ms => new Promise(resolve => setTimeout(resolve, ms));
const median = values => values.sort((a, b) => a - b)[values.length >> 1];

// Draw pictures that differ from frame to frame: some with time to report back, some in one burst that uses up the
// timing buffers, and then a few more to hear about the last ones. timestamps: false hides timestamp queries, as some browsers do.
export async function run({ timestamps, steady, burst, timed }) {
    const request = GPUAdapter.prototype.requestDevice;
    let offered = false;
    GPUAdapter.prototype.requestDevice = function(options) {
        offered = this.features.has('timestamp-query');
        if (!timestamps) options.requiredFeatures = options.requiredFeatures.filter(name => name !== 'timestamp-query');
        return request.call(this, options);
    };
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    [canvas.width, canvas.height] = [320, 180];
    const errors = [], error = console.error;
    console.error = (...args) => { errors.push(args.join(' ')); error(...args); };
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    let tick = 1000;
    const draws = [], draw = () => draws.push(JSON.parse(Mantis.Probe.Program.Draw(tick++)));
    // The timestamps are read after the frame, so they take a moment longer. The first frames also compile programs.
    const rest = async () => {
        renderer.drawn();
        await renderer.idle();
        await wait(20);
    };
    for (let i = 0; i < steady; i++) { draw(); await rest(); }
    for (let i = 0; i < burst; i++) draw();
    for (let i = 0; i < 4; i++) { await rest(); draw(); }
    // The cost to the page, with the GPU idle before every draw.
    const cpu = [];
    for (let i = 0; i < timed; i++) {
        await renderer.idle();
        const start = performance.now();
        Mantis.Probe.Program.Repeat(tick++);
        cpu.push(performance.now() - start);
        renderer.drawn();
    }
    return { adapter: renderer.adapter, offered, draws, errors, drawMs: cpu.length ? median(cpu) : null, live: renderer.live().buffers.length };
}
