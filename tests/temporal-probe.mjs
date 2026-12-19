import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { readTexture } from './gpu.js';

// IEEE half floats, as the motion target stores them.
function half(bits) {
    const exponent = (bits >> 10) & 31, fraction = bits & 1023, sign = bits & 32768 ? -1 : 1;
    if (exponent === 0) return sign * 2 ** -14 * (fraction / 1024);
    if (exponent === 31) return fraction ? NaN : sign * Infinity;
    return sign * 2 ** (exponent - 15) * (1 + fraction / 1024);
}

// Draw every shot at its size. Read the motion vectors back from the C# host's motion target and
// sample them at the fixture's probe pixels, counted from the top left like the desktop readback.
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
            const texture = Mantis.Probe.Program.MotionTexture();
            if (!texture) throw new Error('No motion target after ' + shot.Name);
            const bytes = await readTexture(texture, shot.Width, shot.Height, 8);
            const motion = new Uint16Array(bytes.buffer, bytes.byteOffset, bytes.length / 2);
            report.Measured = report.Probes.flatMap(({ X, Y }) => {
                const offset = 4 * (Y * shot.Width + X);
                return Array.from(motion.subarray(offset, offset + 4), half);
            });
        }
        report.png = await stats.png();
        return report;
    });
}
