import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, mode, quality, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality, capture: true });
    const results = [];
    for (let frame = 0; frame < frames; frame++) {
        const report = JSON.parse(Mantis.Probe.Program.Render(mode, frame));
        report.png = await renderer.png();
        results.push(report);
    }
    return results;
}
