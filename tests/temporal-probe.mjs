import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Draw every shot at its size. Sample the motion vectors at the fixture's probe pixels, counted
// from the top left like the SDL readback.
export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Shots[0].Width;
    canvas.height = study.Shots[0].Height;
    const stats = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Load(JSON.stringify(study));
    let report;
    const game = stats.instrument({ Draw: index => { report = JSON.parse(Mantis.Probe.Program.Draw(index)); } });
    return stats.each(study.Shots, async (shot, index) => {
        if (canvas.width !== shot.Width) canvas.width = shot.Width;
        if (canvas.height !== shot.Height) canvas.height = shot.Height;
        game.Draw(index);
        report.Status = window.mantisProfile.temporalStatus;
        if (report.Probes.length) {
            const motion = stats.readMotion();
            report.Measured = report.Probes.flatMap(({ X, Y }) => {
                const offset = 4 * ((shot.Height - 1 - Y) * shot.Width + X);
                return Array.from(motion.subarray(offset, offset + 4));
            });
        }
        report.png = await stats.png();
        return report;
    });
}
