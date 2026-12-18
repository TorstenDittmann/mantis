import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

// Draw every shot at its size. Sample the motion vectors at the fixture's probe pixels, counted
// from the top left like the SDL readback.
export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Shots[0].Width;
    canvas.height = study.Shots[0].Height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic' });
    const stats = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Load(JSON.stringify(study));
    let report;
    const game = stats.instrument({ Draw: index => { report = JSON.parse(Mantis.Probe.Program.Draw(index)); } });
    return study.Shots.map((shot, index) => {
        if (canvas.width !== shot.Width) canvas.width = shot.Width;
        if (canvas.height !== shot.Height) canvas.height = shot.Height;
        game.Draw(index);
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed at shot ' + index);
        report.Status = window.mantisProfile.temporalStatus;
        if (report.Probes.length) {
            const motion = stats.readMotion();
            report.Measured = report.Probes.flatMap(({ X, Y }) => {
                const offset = 4 * ((shot.Height - 1 - Y) * shot.Width + X);
                return Array.from(motion.subarray(offset, offset + 4));
            });
        }
        report.png = canvas.toDataURL('image/png').split(',')[1];
        return report;
    });
}
