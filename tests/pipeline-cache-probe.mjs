import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { clearPipelineCache } from './gpu.js';

// Draw each step of the fixture once, timed until the device finished it, then again for a capture.
// background: true compiles as the page does, off the browser's GPU thread, and draws a held frame again.
// blocking counts the calls that would freeze every tab while they compile.
// replay: true draws each step's two frames once more from a fresh history, with every pipeline ready.
// prepare: true finds and builds every step's pipelines before the first step draws.
// cache: false draws without the pipeline cache. clear drops the stored cache first, for a cold start.
export async function run({ width, height, fixture, cache = true, clear = false, keep = 4, background = false, replay = false, prepare = false }) {
    let blocking = 0;
    const create = GPUDevice.prototype.createRenderPipeline;
    GPUDevice.prototype.createRenderPipeline = function (descriptor) {
        blocking++;
        return create.call(this, descriptor);
    };
    if (clear) await clearPipelineCache();
    const start = performance.now();
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'auto', capture: true, background, pipelineCache: cache && { keep } });
    const opened = { openMs: performance.now() - start, ...renderer.pipelines() };
    const Program = Mantis.Probe.Program;
    Program.Setup(JSON.stringify(fixture));
    const settled = async () => {
        renderer.drawn();
        while (renderer.busy) await new Promise(resolve => setTimeout(resolve, 0));
    };
    const left = [];
    if (prepare) {
        left.push(Program.Prepare());
        while (left.at(-1) > 0) {
            left.push(Program.BuildPrepared());
            await new Promise(resolve => setTimeout(resolve, 10));
        }
    }
    const steps = [];
    for (let step = 0; step < Program.Steps(); step++) {
        const before = renderer.pipelines();
        const begin = performance.now();
        let draws = 0;
        await renderer.settle(() => { draws++; Program.Render(step, 0); });
        await settled();
        const ms = performance.now() - begin;
        const after = renderer.pipelines();
        await renderer.settle(() => Program.Render(step, 1));
        const png = await renderer.png();
        let replayed = null;
        if (replay) {
            Program.Reset();
            for (const frame of [0, 1]) await renderer.settle(() => Program.Render(step, frame));
            replayed = await renderer.png();
        }
        steps.push({
            replayed,
            effect: fixture.Effects[step], ms, compiled: after.compiled - before.compiled, hits: after.hits - before.hits,
            effects: Program.Effects(), png, held: draws - 1,
        });
    }
    await renderer.flushPipelines();
    GPUDevice.prototype.createRenderPipeline = create;
    return { opened, left, steps, blocking, totals: renderer.pipelines(), host: JSON.parse(Program.Stats()) };
}
