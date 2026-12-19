import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Draw each debug pass of the fixture and return the canvas. Motion draws the previous frame first.
export async function run({ requests }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 128;
    canvas.height = 64;
    // A multisampled canvas checks that debug frames still draw single-sampled.
    const renderer = await createRenderer(canvas, runtime, { quality: 'cinematic', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (view, second, env) => Mantis.Probe.Program.Render(view, second, env) });
    return requests.map(({ request, view, environment }) => {
        if (view === 10) game.Draw(view, false, environment);
        game.Draw(view, true, environment);
        const p = window.mantisProfile;
        const png = await renderer.png();
        return { request, stages: p.stages, worldFormat: p.worldFormat ?? null, png };
    });
}
