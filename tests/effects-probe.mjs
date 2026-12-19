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

// Draw every shot, repeating timed shots, and return the frame, the effects that ran and, where
// asked, the motion vectors of the C# host's motion target, top row first like the desktop readback.
export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Shots[0].Width;
    canvas.height = study.Shots[0].Height;
    const stats = await createRenderer(canvas, runtime, { quality, profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    const game = stats.instrument({ Draw: index => Mantis.Probe.Program.Draw(index) });
    return stats.each(study.Shots, async (shot, index) => {
        const times = [];
        for (let r = 1; r < shot.Repeat; r++) {
            const start = performance.now();
            game.Draw(index);
            // Wait for the frame to finish, as the desktop host does.
            await stats.pixels();
            times.push(performance.now() - start);
        }
        game.Draw(index);
        const p = window.mantisProfile;
        times.sort((a, b) => a - b);
        const report = { Name: shot.Name, Effects: p.effects, Count: p.targetCount, Bytes: p.textures.targetBytes,
            Ms: times.length ? times[Math.floor(times.length / 2)] : 0, Temporal: p.temporalStatus };
        if (shot.Motion) {
            const texture = Mantis.Probe.Program.MotionTexture();
            if (!texture) throw new Error('No motion target for ' + shot.Name);
            const raw = await readTexture(texture, shot.Width, shot.Height, 8);
            const halves = new Uint16Array(raw.buffer, raw.byteOffset, raw.length / 2);
            const bytes = new Uint8Array(Float32Array.from(halves, half).buffer);
            let text = '';
            for (let i = 0; i < bytes.length; i += 8192) text += String.fromCharCode(...bytes.subarray(i, i + 8192));
            report.motion = btoa(text);
        }
        report.png = await stats.png();
        return report;
    });
}
