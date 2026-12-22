import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, fixture, modes }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    // One page draws every mode, because a bake takes longer than the frames.
    const results = {};
    for (const mode of modes) {
        results[mode] = [];
        for (let index = 0; index < fixture.Years.length; index++) {
            Mantis.Probe.Program.Render(JSON.stringify(fixture), mode, index);
            results[mode].push(await renderer.png());
        }
    }
    return results;
}
