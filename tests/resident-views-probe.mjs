import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { readTexture } from './gpu.js';

export async function run({ mode }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 384;
    canvas.height = 256;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const results = [];
    for (let i = 0; i < 17; i++) {
        const report = JSON.parse(Mantis.Probe.Program.Render(mode, i));
        if (i === 2) {
            const bytes = await readTexture(Mantis.Probe.Program.MotionTexture(), 384, 256, 8);
            report.motion = Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', bytes)));
        }
        report.png = await renderer.png();
        results.push(report);
    }
    return results;
}
