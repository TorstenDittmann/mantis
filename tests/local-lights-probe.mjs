import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });

    // Observe the real tile atlas lifetime independently of renderer counters.
    const atlases = new Set();
    let releases = 0;
    const allocate = gl.texStorage2D.bind(gl), remove = gl.deleteTexture.bind(gl);
    gl.texStorage2D = (target, levels, format, w, h) => {
        allocate(target, levels, format, w, h);
        if (format === gl.DEPTH_COMPONENT24 && w === 6 * 128 && h === 4 * 128)
            atlases.add(gl.getParameter(gl.TEXTURE_BINDING_2D));
    };
    gl.deleteTexture = texture => {
        remove(texture);
        if (atlases.delete(texture)) {
            if (gl.isTexture(texture)) throw Error('Local shadow atlas still live');
            releases++;
        }
    };
    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (...args) => Mantis.Probe.Program.Render(...args) });
    return frames.map(frame => {
        game.Draw(width, height, ...frame);
        const profile = window.mantisProfile;
        const faces = profile.localShadowFaces;
        if (faces !== renderer.localShadowFaces || atlases.size !== Number(faces > 0))
            throw Error(JSON.stringify({ frame, faces, rendererFaces: renderer.localShadowFaces, atlases: atlases.size }));
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('WebGL courtyard draw failed');
        return { faces, targets: profile.targetCount, bytes: profile.textures.targetBytes, releases, png };
    });
}
