import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { readTexture } from './gpu.js';

export async function run({ width, height, mode, scenario, frames, crowd }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const results = [];
    for (let frame = 0; frame < frames; frame++) {
        const report = JSON.parse(Mantis.Probe.Program.Render(mode, scenario, frame, frames, crowd));
        const motion = Mantis.Probe.Program.MotionTexture();
        if (motion) {
            const bytes = await readTexture(motion, width, height, 8);
            let text = '';
            for (let i = 0; i < bytes.length; i += 32768) text += String.fromCharCode(...bytes.subarray(i, i + 32768));
            report.motion = btoa(text);
        }
        report.png = await renderer.png();
        results.push(report);
    }
    return results;
}
