import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { readTexture } from './gpu.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(width, height, frame) });
    let copied = 0;
    const copy = GPUCommandEncoder.prototype.copyTextureToTexture;
    GPUCommandEncoder.prototype.copyTextureToTexture = function (source, destination, size) {
        // Exclude the full-screen camera depth copy used by contact shadows.
        const {format, width, height} = source.texture;
        if (format === 'depth32float' && width === 4 * height && (height === 1024 || height === 256))
            copied += size.width * size.height * 4;
        return copy.apply(this, arguments);
    };
    return renderer.each(frames, async frame => {
        copied = 0;
        game.Draw(frame);
        const profile = window.mantisProfile;
        let depthHash = null;
        if (frame[0] === 4 || frame[0] === 6) {
            if (copied !== profile.staticCascadeCopyBytes) throw Error('Unexpected depth copy size ' + copied);
            const size = frame[0] === 6 && frame[2] ? 256 : 1024;
            const depth = await readTexture(Mantis.Probe.Program.ShadowTexture(), size * (frame[2] || 1), size);
            if (!new Float32Array(depth.buffer).some(z => z > 0 && z < 1)) throw Error('Empty depth atlas');
            depthHash = Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', depth))).join(',');
        }
        const png = await renderer.png();
        return {
            depthHash,
            cascades: profile.passes.shadow?.cascades ?? [], faces: profile.localShadowFaces,
            dropped: profile.localShadowsDropped, shadowCascades: profile.shadowCascades,
            bypassed: profile.staticCascadeBypassed, copyBytes: profile.staticCascadeCopyBytes,
            reused: profile.reusedSunDepth, indirect: profile.shadowIndirectDrawCalls ?? 0,
            scratch: profile.shadowScratchBytes ?? 0, candidates: profile.shadowCandidates ?? 0,
            targets: profile.targetCount, bytes: profile.textures.targetBytes, releases: profile.targetReleases,
            depth: profile.stages.includes('depth'),
            live: renderer.live().textures.filter(t => t.format.startsWith('depth')).length,
            splits: JSON.parse(Mantis.Probe.Program.Describe(width, height, frame)), png
        };
    });
}
