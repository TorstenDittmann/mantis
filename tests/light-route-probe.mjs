import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

const wait = ms => new Promise(resolve => setTimeout(resolve, ms));

// Draw each route frame, read it back and keep the profile. GPU times arrive with a later draw.
export async function run({ width, height, ticks }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const draw = async tick => {
        const frame = Mantis.Probe.Program.Render(width, height, tick);
        const { gpuStatus, gpuSourceFrame, gpuSourceTick, gpuStageMask, gpuPlanMask, gpuTickNs, gpuStages, submissionMs,
            localLights, localShadowFaces, localShadowRedraws } = window.mantisProfile;
        const png = await renderer.png();
        await wait(20);
        return { tick, frame, png, gpuStatus, gpuSourceFrame, gpuSourceTick, gpuStageMask, gpuPlanMask, gpuTickNs, gpuMs: gpuStages,
            submissionMs, lights: localLights, faces: localShadowFaces, redraws: localShadowRedraws };
    };
    const frames = await renderer.each(ticks, draw);
    const late = await renderer.each([0, 0, 0], draw);
    for (const frame of late) delete frame.png;
    return { renderer: renderer.adapter, frames, late };
}
