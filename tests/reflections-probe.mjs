import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Draw every shot of the study in order on one renderer, so reflection histories carry over.
export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Width;
    canvas.height = study.Height;
    const stats = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    let lines;
    const game = stats.instrument({ Draw: index => { lines = Mantis.Probe.Program.Draw(index); } });
    return stats.each(study.Shots, async (_, index) => {
        game.Draw(index);
        const p = window.mantisProfile;
        const [report, host] = lines.split('\n').map(line => JSON.parse(line));
        return { report, status: { occlusion: p.occlusionStatus, reflections: p.reflectionStatus,
            probes: p.reflectionProbes, steps: p.reflectionSteps, samples: p.occlusionSamples,
            resets: host.resets, reason: host.reason, bytes: p.textures.targetBytes, count: p.targetCount },
            png: await stats.png() };
    });
}
