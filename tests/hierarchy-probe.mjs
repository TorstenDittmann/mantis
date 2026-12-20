import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ mode, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 385;
    canvas.height = 257;
    const renderer = await createRenderer(canvas, runtime, { quality, capture: true });
    const results = [];
    for (let i = 0; i < 11; i++) {
        const report = JSON.parse(Mantis.Probe.Program.Render(mode, i));
        report.png = await renderer.png();
        results.push(report);
    }
    return results;
}
