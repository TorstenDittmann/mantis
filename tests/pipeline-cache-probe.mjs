import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { clearPipelineCache } from './gpu.js';

// Draw each step of the fixture once, timed until the device finished it, then again for a capture.
// cache: false draws without the pipeline cache. clear drops the stored cache first, for a cold start.
export async function run({ width, height, fixture, cache = true, clear = false, keep = 4 }) {
    if (clear) await clearPipelineCache();
    const start = performance.now();
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'auto', capture: true, pipelineCache: cache && { keep } });
    const opened = { openMs: performance.now() - start, ...renderer.pipelines() };
    const Program = Mantis.Probe.Program;
    Program.Setup(JSON.stringify(fixture));
    const settled = async () => {
        renderer.drawn();
        while (renderer.busy) await new Promise(resolve => setTimeout(resolve, 0));
    };
    const steps = [];
    for (let step = 0; step < Program.Steps(); step++) {
        const before = renderer.pipelines();
        const begin = performance.now();
        Program.Render(step, 0);
        await settled();
        const ms = performance.now() - begin;
        const after = renderer.pipelines();
        Program.Render(step, 1);
        const png = await renderer.png();
        steps.push({
            effect: fixture.Effects[step], ms, compiled: after.compiled - before.compiled, hits: after.hits - before.hits,
            effects: Program.Effects(), png,
        });
    }
    await renderer.flushPipelines();
    return { opened, steps, totals: renderer.pipelines(), host: JSON.parse(Program.Stats()) };
}
