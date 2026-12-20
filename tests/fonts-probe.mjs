import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ fonts }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 640;
    canvas.height = 360;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    Mantis.Probe.Program.Render(fonts.join(','));
    return { png: await renderer.png() };
}
