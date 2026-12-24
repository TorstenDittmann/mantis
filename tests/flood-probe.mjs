import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(width, height, frame) });
    const shots = await renderer.each(frames, async frame => {
        game.Draw(frame);
        return { png: await renderer.png() };
    });
    return { track: Mantis.Probe.Program.Tracks(0), frames: shots };
}
