import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ scale }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 320 * scale;
    canvas.height = 180 * scale;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    Mantis.Probe.Program.Render();
    return { png: await renderer.png() };
}
