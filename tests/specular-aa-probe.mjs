import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ count }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 288;
    canvas.height = 128;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const frames = [];
    for (let i = 0; i < count; i++) {
        Mantis.Probe.Program.Render(i);
        frames.push(await renderer.png());
    }
    return frames;
}
