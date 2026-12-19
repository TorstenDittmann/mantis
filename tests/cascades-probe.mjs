import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(width, height, frame) });
    return renderer.each(frames, async frame => {
        game.Draw(frame);
        const profile = window.mantisProfile;
        const png = await renderer.png();
        return {
            cascades: profile.passes.shadow?.cascades ?? [], faces: profile.localShadowFaces,
            dropped: profile.localShadowsDropped, shadowCascades: profile.shadowCascades,
            targets: profile.targetCount, bytes: profile.textures.targetBytes, releases: profile.targetReleases,
            depth: profile.stages.includes('depth'),
            live: renderer.live().textures.filter(t => t.format.startsWith('depth')).length,
            splits: JSON.parse(Mantis.Probe.Program.Describe(width, height, frame)), png
        };
    });
}
