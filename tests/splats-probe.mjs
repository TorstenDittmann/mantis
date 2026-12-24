import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const game = renderer.instrument({ Draw: shot => Mantis.Probe.Program.Render(shot) });
    return renderer.each(shots, async shot => {
        const start = performance.now();
        game.Draw(shot);
        const png = await renderer.png();
        return { drawn: Mantis.Probe.Program.Drawn(), ms: performance.now() - start, png };
    });
}
