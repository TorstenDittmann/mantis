import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// fixed: draw each view at each fixed scale and return the settled frames.
// cross: measure both views at full scale, then cross the expensive view twice with a budget between them.
// The page cannot block on the device, so it times each frame until its work is done and reports that to the host.
export async function run({ mode, width, height, scales, route, layers }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const probe = Mantis.Probe.Program;
    const game = renderer.instrument({ Draw: view => probe.Render(view) });
    if (mode === 'fixed') {
        const frames = scales.flatMap(scale => [0, 1].map(view => ({ scale, view })));
        return renderer.each(frames, async ({ scale, view }) => {
            probe.SetResolution(0, scale, scale);
            for (let i = 0; i < 12; i++) game.Draw(view);
            const p = window.mantisProfile;
            return {
                scale: p.quality.renderScale ?? 1, view, width: p.width, height: p.height,
                renderWidth: p.quality.renderWidth ?? p.width, renderHeight: p.quality.renderHeight ?? p.height, targets: p.targetCount, png: await renderer.png()
            };
        });
    }
    probe.Configure(layers);
    const idle = () => new Promise(resolve => setTimeout(resolve, 0));
    async function draw(view) {
        const start = performance.now();
        game.Draw(view);
        renderer.drawn();
        while (renderer.busy) await idle();
        const ms = performance.now() - start;
        probe.Finished(ms);
        return ms;
    }
    async function median(view, count) {
        const times = [];
        for (let i = 0; i < count; i++) times.push(await draw(view));
        times.sort((a, b) => a - b);
        return times[times.length >> 1];
    }
    probe.SetResolution(0, 1, 1);
    await median(1, 3);
    const cheap = await median(1, 7), expensive = await median(0, 7);
    const budget = (cheap + expensive) / 2;
    probe.SetResolution(budget, .5, 1);
    const frames = [];
    for (const [view, count] of route)
        for (let i = 0; i < count; i++) {
            const ms = await draw(view);
            const p = window.mantisProfile;
            frames.push({ view, ms, scale: p.quality.renderScale, width: p.width, height: p.height,
                renderWidth: p.quality.renderWidth, renderHeight: p.quality.renderHeight });
        }
    return { cheap, expensive, budget, frames };
}
