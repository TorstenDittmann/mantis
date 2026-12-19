import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, fixture, mode }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const frames = [], stats = [];
    for (let index = 0; index < fixture.Times.length; index++) {
        stats.push(JSON.parse(Mantis.Probe.Program.Render(JSON.stringify(fixture), mode, index)));
        frames.push(await renderer.png());
    }
    return { frames, stats };
}
