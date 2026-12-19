import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Load one prepared asset folder into the probe, then draw each frame and read it back.
export async function run({ folder, files, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 320;
    canvas.height = 200;

    for (const name of files) {
        const response = await fetch(`${folder}/${name}`);
        if (!response.ok) throw Error(`Missing ${name}`);
        Mantis.Probe.Program.Add(name, new Uint8Array(await response.arrayBuffer()));
    }
    // Large textures whose mips the GPU generates: it renders into a view of each lower level.
    const generated = new Set();
    const createView = GPUTexture.prototype.createView;
    GPUTexture.prototype.createView = function (descriptor) {
        if (this.width >= 2048 && descriptor?.baseMipLevel > 0) generated.add(this);
        return createView.call(this, descriptor);
    };
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    // The compression features the renderer's device may enable, independently of the host's choice.
    const adapter = await navigator.gpu.requestAdapter({ powerPreference: 'high-performance' });
    const features = ['texture-compression-bc', 'texture-compression-astc', 'texture-compression-etc2']
        .filter(feature => adapter.features.has(feature));
    const game = renderer.instrument({ Draw: frame => Mantis.Probe.Program.Render(frame) });
    const results = await renderer.each(frames, async frame => {
        game.Draw(frame);
        const p = window.mantisProfile;
        const png = await renderer.png();
        // Material images as the GPU holds them.
        const textures = renderer.live().textures.filter(t => t.width >= 2048);
        return {
            bytes: p.textures.materialBytes, upload: p.uploadedBytes, encoding: Mantis.Probe.Program.Encoding() || null, png,
            formats: [...new Set(textures.map(t => t.format))].sort(),
            generated: generated.size,
        };
    });
    Mantis.Probe.Program.Forget();
    return { results, adapter: renderer.adapter, features };
}
