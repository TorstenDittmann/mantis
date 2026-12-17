import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ width, height, shots }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });

    // Independent of the host's byte counters. Rotating a light cannot replace
    // its texture, disabling it must retire the handle, and reactivation uploads once.
    const maps = new Set();
    let uploads = 0, releases = 0;
    const send = gl.texImage2D.bind(gl), remove = gl.deleteTexture.bind(gl);
    gl.texImage2D = (...args) => {
        send(...args);
        if (args[2] === gl.RGBA16F && args[3] === 6 * 26 && args[4] === 8 * 26) {
            maps.add(gl.getParameter(gl.TEXTURE_BINDING_2D));
            uploads++;
        }
    };
    gl.deleteTexture = handle => {
        remove(handle);
        if (maps.delete(handle)) {
            if (gl.isTexture(handle)) throw Error('Environment texture still live');
            releases++;
        }
    };

    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (rotation, intensity) => Mantis.Probe.Program.Render(rotation, intensity) });
    return shots.map(([rotation, intensity]) => {
        game.Draw(rotation, intensity);
        const p = window.mantisProfile;
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('Environment draw failed');
        return { bytes: p.textures.environmentBytes, upload: p.uploadedBytes, hdr: p.hdrStatus,
            maps: maps.size, uploads, releases, png };
    });
}
