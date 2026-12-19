import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames, repeats, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(width, height, frame) });
    return renderer.each(frames, async frame => {
        game.Draw(frame);
        const profile = window.mantisProfile;
        const png = await renderer.png();
        // Median wall time to a finished frame. Reading the frame back waits for the GPU.
        const times = [];
        for (let r = 0; r < repeats; r++) {
            const start = performance.now();
            game.Draw(frame);
            await renderer.pixels();
            times.push(performance.now() - start);
        }
        times.sort((a, b) => a - b);
        return {
            stages: profile.stages, steps: profile.atmosphereSteps, format: profile.worldFormat,
            ms: repeats ? times[repeats >> 1] : 0, png
        };
    });
}
