import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ modes }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 480;
    canvas.height = 270;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    // One page draws every mode, because a bake takes longer than the frames.
    const results = {};
    for (const mode of modes) {
        results[mode] = [];
        for (let i = 0; i < 18; i++) {
            const report = JSON.parse(Mantis.Probe.Program.Render(mode, i));
            report.png = await renderer.png();
            results[mode].push(report);
        }
    }
    return results;
}
