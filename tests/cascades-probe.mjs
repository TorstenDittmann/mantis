import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false, preserveDrawingBuffer: true });

    // Count real depth texture releases independently of the renderer's counters.
    const depthTextures = new Set();
    let releases = 0;
    const allocate = gl.texStorage2D.bind(gl), remove = gl.deleteTexture.bind(gl);
    gl.texStorage2D = (target, levels, format, w, h) => {
        allocate(target, levels, format, w, h);
        if (format === gl.DEPTH_COMPONENT24) depthTextures.add(gl.getParameter(gl.TEXTURE_BINDING_2D));
    };
    gl.deleteTexture = texture => {
        remove(texture);
        if (depthTextures.delete(texture)) releases++;
    };
    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(width, height, frame) });
    return frames.map(frame => {
        game.Draw(frame);
        const profile = window.mantisProfile;
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('WebGL cascade draw failed');
        return {
            cascades: profile.passes.shadow?.cascades ?? [], faces: profile.localShadowFaces,
            dropped: profile.localShadowsDropped, shadowCascades: profile.shadowCascades,
            targets: profile.targetCount, bytes: profile.textures.targetBytes, releases,
            depth: profile.stages.includes('depth'), live: depthTextures.size,
            splits: JSON.parse(Mantis.Probe.Program.Describe(width, height, frame)), png
        };
    });
}
