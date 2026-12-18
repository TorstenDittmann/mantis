import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

// Draw each route frame, read it back and keep the profile. With EXT_disjoint_timer_query_webgl2,
// wait up to two seconds per frame for its GPU pass timings before drawing the next one.
export async function run({ width, height, ticks }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });
    const debug = gl.getExtension('WEBGL_debug_renderer_info');
    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (...args) => Mantis.Probe.Program.Render(...args) });
    const frames = [];
    for (const tick of ticks) {
        game.Draw(width, height, tick);
        const profile = window.mantisProfile;
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error(`WebGL route draw failed at ${tick}`);
        const deadline = performance.now() + 2000;
        while (profile.gpuStatus === 'pending' && performance.now() < deadline)
            await new Promise(resolve => requestAnimationFrame(resolve));
        const gpu = Object.fromEntries(Object.entries(profile.passes)
            .filter(([, pass]) => pass).map(([name, pass]) => [name, pass.gpuMs]));
        frames.push({ tick, png, gpuStatus: profile.gpuStatus, gpu, submissionMs: profile.submissionMs,
            lights: profile.localLights, faces: profile.localShadowFaces });
    }
    return { renderer: debug ? gl.getParameter(debug.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER),
        frames };
}
