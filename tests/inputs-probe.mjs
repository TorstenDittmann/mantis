import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ surfaces, frames, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;
    const renderer = await createRenderer(canvas, runtime, { quality, capture: true });
    return renderer.each(frames, async frame => {
        Mantis.Probe.Program.Render(surfaces, frame);
        return { png: await renderer.png() };
    });
}
