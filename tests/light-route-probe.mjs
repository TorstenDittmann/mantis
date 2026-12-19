import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Draw each route frame, read it back and keep the profile.
export async function run({ width, height, ticks }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (...args) => Mantis.Probe.Program.Render(...args) });
    const frames = await renderer.each(ticks, async tick => {
        game.Draw(width, height, tick);
        const profile = window.mantisProfile;
        const png = await renderer.png();
        const gpu = Object.fromEntries(Object.entries(profile.passes)
            .filter(([, pass]) => pass).map(([name, pass]) => [name, pass.gpuMs]));
        return { tick, png, gpuStatus: profile.gpuStatus, gpu, submissionMs: profile.submissionMs,
            lights: profile.localLights, faces: profile.localShadowFaces };
    });
    return { renderer: renderer.adapter, frames };
}
