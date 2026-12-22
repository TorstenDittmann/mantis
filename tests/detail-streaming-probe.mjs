import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ mode, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 128;
    const results = [];
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    while (results.length < shots) {
        const text = Mantis.Probe.Program.Next(mode);
        if (text === '') continue;
        const report = JSON.parse(text);
        report.png = await renderer.png();
        results.push(report);
    }
    return results;
}
