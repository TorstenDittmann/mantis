import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    // Count live material textures independently of the host's memory counters: the small RGBA
    // images, less those the first, empty frame already holds, such as the white scene atlas.
    const images = () => renderer.live().textures.filter(t =>
        (t.format === 'rgba8unorm' || t.format === 'rgba8unorm-srgb') && t.width <= 2 && t.height <= 2);
    let baseline = null;
    return renderer.each(frames, async mode => {
        game.Draw(mode);
        const live = images();
        baseline ??= live.length;
        const p = window.mantisProfile;
        const png = await renderer.png();
        return { bytes: p.textures.materialBytes, upload: p.uploadedBytes, faces: p.localShadowFaces, png,
            live: live.length - baseline, mipped: live.filter(t => t.mips > 1).length };
    });
}
