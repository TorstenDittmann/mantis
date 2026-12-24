import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const { Program } = Mantis.Probe;
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const frames = [];
    for (let index = 0; index < Program.Frames(); index++) {
        Program.Render(index, width / height);
        frames.push(await renderer.png());
    }
    return { frames, state: Program.Same() };
}
