import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ fonts }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 640;
    canvas.height = 360;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    Mantis.Probe.Program.Render(fonts.join(','), 0);
    const png = await renderer.png();
    Mantis.Probe.Program.Render(fonts.join(','), 1);
    return { png, ui: await renderer.png() };
}
