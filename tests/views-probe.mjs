import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ frames, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;
    const renderer = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    return renderer.each(frames, async mode => {
        game.Draw(mode);
        const p = window.mantisProfile;
        const png = await renderer.png();
        return { textures: p.textures.renderTextures, stages: p.stages, views: p.passes.views?.drawCalls ?? 0,
            targets: p.targetCount, png };
    });
}
