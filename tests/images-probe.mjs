import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ steps }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 640;
    canvas.height = 360;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    // Changes build on each other, so draw every step with the kept images first and copy it afterwards.
    const frames = [];
    for (let step = 0; step < steps; step++) {
        const pair = {};
        for (const copy of [false, true]) {
            Mantis.Probe.Program.Render(step, copy);
            pair[copy ? 'copy' : 'kept'] = await renderer.png();
        }
        frames.push(pair);
    }
    return { frames };
}
