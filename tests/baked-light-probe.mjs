import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, bakes, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    // The desktop run wrote these files. The browser must match their surfaces to its own geometry.
    bakes.forEach((file, blue) =>
        Mantis.Probe.Program.Load(Uint8Array.from(atob(file), c => c.charCodeAt(0)), blue === 1));

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (shot, path) => Mantis.Probe.Program.Render(shot, path) });
    return renderer.each(shots, async ([shot, path]) => {
        game.Draw(shot, path);
        const p = window.mantisProfile;
        return { bytes: p.textures.environmentBytes, png: await renderer.png() };
    });
}
