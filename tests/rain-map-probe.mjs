import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames, surface }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const results = [];
    for (const frame of frames) {
        const cover = Mantis.Probe.Program.Render(width, height, frame, surface);
        results.push({ cover, png: await renderer.png() });
    }
    return results;
}
