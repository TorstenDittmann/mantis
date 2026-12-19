import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (rotation, intensity) => Mantis.Probe.Program.Render(rotation, intensity) });
    return renderer.each(shots, async ([rotation, intensity]) => {
        game.Draw(rotation, intensity);
        const p = window.mantisProfile;
        const png = await renderer.png();
        // Independent of the host's byte counters: the environment map is one live half-float texture
        // while a light is set, and none once it is removed.
        const maps = renderer.live().textures
            .filter(t => t.format === 'rgba16float' && t.width === 6 * 26 && t.height === 8 * 26).length;
        return { bytes: p.textures.environmentBytes, upload: p.uploadedBytes, hdr: p.hdrStatus, maps, png };
    });
}
