import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ mode, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 384;
    canvas.height = 256;
    const results = [];
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    while (!Mantis.Probe.Program.Prepare(mode)) { }
    for (let i = 0; i < frames; i++) {
        const report = JSON.parse(Mantis.Probe.Program.Render(i));
        report.png = await renderer.png();
        results.push(report);
    }
    return results;
}
