import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ shots, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 128;
    const renderer = await createRenderer(canvas, runtime, { quality, capture: true });
    const images = [];
    for (const shot of shots) {
        for (let frame = 0; frame < 3; frame++) Mantis.Probe.Program.Render(shot, frame);
        images.push(await renderer.png());
    }
    return images;
}
