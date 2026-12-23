import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, bakes, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    bakes.forEach((file, night) =>
        Mantis.Probe.Program.Load(Uint8Array.from(atob(file), c => c.charCodeAt(0)), night === 1));

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const game = renderer.instrument({ Draw: shot => Mantis.Probe.Program.Render(shot) });
    return renderer.each(shots, async shot => {
        if (shot.length === 0) {
            Mantis.Probe.Program.Reset();
            return null;
        }
        const start = performance.now();
        game.Draw(shot);
        const png = await renderer.png();
        return { updates: Mantis.Probe.Program.Updates(), ms: performance.now() - start, png };
    });
}
