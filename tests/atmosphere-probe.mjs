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
    const pixel = new Uint8Array(4);
    return renderer.each(frames, async frame => {
        game.Draw(frame);
        const profile = window.mantisProfile;
        const png = await renderer.png();
        // Median wall time to a finished frame. Reading a pixel waits for the GPU.
        const times = [];
        for (let r = 0; r < repeats; r++) {
            const start = performance.now();
            game.Draw(frame);
            gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
            times.push(performance.now() - start);
        }
        times.sort((a, b) => a - b);
        return {
            stages: profile.stages, steps: profile.atmosphereSteps, format: profile.worldFormat,
            ms: repeats ? times[repeats >> 1] : 0, png
        };
    });
}
