import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames, quality }) {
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
        return { stages: window.mantisProfile.stages, png: await renderer.png() };
    });
}
