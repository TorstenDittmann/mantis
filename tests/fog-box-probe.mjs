import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'standard', capture: true });
    return renderer.each(frames, async frame => {
        Mantis.Probe.Program.Render(width, height, frame);
        return { png: await renderer.png() };
    });
}
