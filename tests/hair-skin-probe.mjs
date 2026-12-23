import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 768;
    canvas.height = 256;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    return renderer.each(frames, async frame => {
        Mantis.Probe.Program.Render(frame);
        return { png: await renderer.png() };
    });
}
