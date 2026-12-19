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
    const game = renderer.instrument({ Draw: (...args) => Mantis.Probe.Program.Render(...args) });
    return renderer.each(frames, async frame => {
        game.Draw(width, height, ...frame);
        const profile = window.mantisProfile;
        const faces = profile.localShadowFaces;
        // The tile atlas is a live depth texture exactly while some light casts a shadow.
        const atlases = renderer.live().textures
            .filter(t => t.format.startsWith('depth') && t.width === 6 * 128 && t.height === 4 * 128).length;
        if (atlases !== Number(faces > 0)) throw Error(JSON.stringify({ frame, faces, atlases }));
        const png = await renderer.png();
        return { faces, targets: profile.targetCount, bytes: profile.textures.targetBytes,
            releases: profile.targetReleases, png };
    });
}
