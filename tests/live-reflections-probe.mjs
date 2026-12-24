import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Draw every shot of the study in order on one renderer, so the probe carries over.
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
        const profile = structuredClone(window.mantisProfile);
        return { profile, png: await stats.png() };
    });
}
