import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'standard', capture: true });
    const pngs = [];
    for (const shot of shots) {
        const wrong = Mantis.Probe.Program.Render(shot);
        if (wrong) throw new Error(wrong);
        pngs.push(await renderer.png());
    }
    return pngs;
}
