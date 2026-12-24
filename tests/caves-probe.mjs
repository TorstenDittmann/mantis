import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 480;
    canvas.height = 270;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    return renderer.each(frames, async mode => {
        game.Draw(mode);
        return { triangles: Mantis.Probe.Program.Count(), digest: Mantis.Probe.Program.Hash(), png: await renderer.png() };
    });
}
