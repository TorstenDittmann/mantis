import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Width;
    canvas.height = study.Height;
    const stats = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    const game = stats.instrument({ Draw: index => Mantis.Probe.Program.Draw(index) });
    return stats.each(study.Shots, async (_, index) => {
        game.Draw(index);
        const p = window.mantisProfile;
        // Stale half-float targets must disappear on a switch back to RGBA8.
        const floats = stats.live().textures.filter(t => t.format === 'rgba16float').length;
        return { format: p.worldFormat, status: p.hdrStatus, reason: p.hdrReason, samples: p.quality.samples,
            bytes: p.textures.targetBytes, count: p.targetCount, post: p.passes.postProcess !== null, floats,
            png: await stats.png() };
    });
}
