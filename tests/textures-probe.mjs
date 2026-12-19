import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Load one prepared asset folder into the probe, then draw each frame and read it back.
export async function run({ folder, files, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 320;
    canvas.height = 200;

    // Count compressed and RGBA8 level uploads independently of the host's counters.
    const uploads = { compressed: 0, rgba8: 0, generated: 0 };
    const compressed = gl.compressedTexImage2D.bind(gl), plain = gl.texImage2D.bind(gl), generate = gl.generateMipmap.bind(gl);
    gl.compressedTexImage2D = (...args) => { compressed(...args); uploads.compressed++; };
    gl.texImage2D = (...args) => {
        plain(...args);
        if (args[2] === gl.SRGB8_ALPHA8 || args[2] === gl.RGBA8) uploads.rgba8++;
    };
    gl.generateMipmap = target => { generate(target); uploads.generated++; };

    for (const name of files) {
        const response = await fetch(`${folder}/${name}`);
        if (!response.ok) throw Error(`Missing ${name}`);
        Mantis.Probe.Program.Add(name, new Uint8Array(await response.arrayBuffer()));
    }
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(frame) });
    const results = frames.map(frame => {
        game.Draw(frame);
        const p = window.mantisProfile;
        const png = await renderer.png();
        return { bytes: p.textures.materialBytes, png, uploads: { ...uploads } };
    });
    Mantis.Probe.Program.Forget();
    return { results, formats: renderer.textureFormats, maxAnisotropy: renderer.maxAnisotropy };
}
