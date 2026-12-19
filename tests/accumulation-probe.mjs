import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ frames, resolve, surface, gain, time }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 160;
    canvas.height = 96;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const pngs = [];
    for (const mode of frames) {
        Mantis.Probe.Program.Render(resolve, surface, gain, time, mode);
        pngs.push(await renderer.png());
    }
    return pngs;
}
