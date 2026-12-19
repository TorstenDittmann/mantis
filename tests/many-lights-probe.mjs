import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    return renderer.each(frames, async mode => {
        Mantis.Probe.Program.Render(width, height, mode);
        const png = await renderer.png();
        const profile = window.mantisProfile;
        return { lights: profile.localLights.visible, assignments: profile.localLights.assignments,
            faces: profile.localShadowFaces, png };
    });
}
