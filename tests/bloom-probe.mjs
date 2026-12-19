import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Width;
    canvas.height = study.Height;
    // Count live textures so a released bloom chain is visible.
    const live = new Set();
    const create = gl.createTexture.bind(gl), remove = gl.deleteTexture.bind(gl);
    gl.createTexture = () => { const t = create(); live.add(t); return t; };
    gl.deleteTexture = t => { live.delete(t); remove(t); };
    const stats = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    const game = stats.instrument({ Draw: index => Mantis.Probe.Program.Draw(index) });
    return stats.each(study.Shots, async (_, index) => {
        game.Draw(index);
        const p = window.mantisProfile;
        return { status: p.hdrStatus, levels: p.bloomLevels, samples: p.quality.samples, count: p.targetCount,
            bytes: p.textures.targetBytes, textures: live.size,
            png: await stats.png() };
    });
}
