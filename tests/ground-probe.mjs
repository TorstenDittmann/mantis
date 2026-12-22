import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ surface, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 320;
    canvas.height = 240;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(surface, mode) });
    return renderer.each(frames, async mode => {
        game.Draw(mode);
        return { triangles: Mantis.Probe.Program.Count(), expected: Mantis.Probe.Program.Reference(mode), png: await renderer.png() };
    });
}
