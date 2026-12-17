import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });

    // Check actual driver calls independently of the host's memory counters.
    // The ordinary atlas uses RGBA and the offscreen targets use texStorage2D.
    const images = new Set();
    let uploads = 0, releases = 0, mips = 0;
    const send = gl.texImage2D.bind(gl), remove = gl.deleteTexture.bind(gl), generate = gl.generateMipmap.bind(gl);
    gl.texImage2D = (...args) => {
        send(...args);
        if (args[2] === gl.SRGB8_ALPHA8 || args[2] === gl.RGBA8) {
            images.add(gl.getParameter(gl.TEXTURE_BINDING_2D));
            uploads++;
        }
    };
    gl.generateMipmap = target => {
        generate(target);
        if (images.has(gl.getParameter(gl.TEXTURE_BINDING_2D))) mips++;
    };
    gl.deleteTexture = handle => {
        remove(handle);
        if (images.delete(handle)) {
            if (gl.isTexture(handle)) throw Error('Material texture still live');
            releases++;
        }
    };

    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    return frames.map(mode => {
        game.Draw(mode);
        const p = window.mantisProfile;
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('Mapped material draw failed');
        return { bytes: p.textures.materialBytes, upload: p.uploadedBytes, faces: p.localShadowFaces, png,
            live: images.size, uploads, releases, mips };
    });
}
