import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

// Draw every shot of the study in order on one renderer, so reflection histories carry over.
export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Width;
    canvas.height = study.Height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic' });
    const stats = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    let lines;
    const game = stats.instrument({ Draw: index => { lines = Mantis.Probe.Program.Draw(index); } });
    return study.Shots.map((_, index) => {
        game.Draw(index);
        const p = window.mantisProfile;
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed at shot ' + index);
        const [report, host] = lines.split('\n').map(line => JSON.parse(line));
        return { report, status: { occlusion: p.occlusionStatus, reflections: p.reflectionStatus,
            probes: p.reflectionProbes, steps: p.reflectionSteps, samples: p.occlusionSamples,
            resets: host.resets, reason: host.reason, bytes: p.textures.targetBytes, count: p.targetCount },
            png: canvas.toDataURL('image/png').split(',')[1] };
    });
}
