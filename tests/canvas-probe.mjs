import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run(c) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = c.Width;
    canvas.height = c.Height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    Mantis.Probe.Program.Render(c.Width, c.Height, c.X, c.Y, c.Bars, c.Fine, c.Smooth, c.Lit);
    return { png: await renderer.png() };
}
